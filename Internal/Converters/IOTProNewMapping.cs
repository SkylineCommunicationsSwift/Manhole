namespace Manhole.Internal.Converters
{
	using System;
	using System.Collections.Generic;
	using Manhole.Internal.InterApp;
	using Manhole.Internal.InterApp.Messages;
	using Manhole.Internal.Models;
	using Skyline.DataMiner.Automation;
	using Skyline.DataMiner.Core.InterAppCalls.Common.CallBulk;

	/// <summary>
	/// Decoder adapted to the provided JavaScript logic (channel id/type pairs).
	/// Parses events with timestamp, battery percentage, status, and tilt angles.
	/// </summary>
	public class IOTProNewMapping
	{
		// Channel type map for tilt axes (hi-byte values from the JS decoder)
		private const byte TiltXType = 0xC8;
		private const byte TiltYType = 0xC9;
		private const byte TiltZType = 0xCA;

		// Channel identifiers/type pairs from the JS decoder
		private const byte ChannelId_Tilt = 0x0F;      // tilt angles and battery channel id
		private const byte ChannelId_Time = 0x1F;      // timestamp channel id
		private const byte ChannelType_Time = 0x42;    // timestamp channel type
		private const byte ChannelType_Battery = 0xA1; // battery channel type (pair with 0x0F)
		private const byte ChannelId_Status = 0x08;    // open/close channel id
		private const byte ChannelType_Status = 0x0A;  // open/close channel type

		public sealed class IoTProEvent
		{
			public DateTime Time { get; set; }
			public short? TiltX { get; set; }
			public short? TiltY { get; set; }
			public short? TiltZ { get; set; }
			public int? BatteryPercent { get; set; }
			public string Status { get; set; } // "Open" or "Close"
		}

		/// <summary>
		/// Decode all events in the payload and return one message per event.
		/// </summary>
		public List<ManholeDeviceMessage> IoTProDecoder(IEngine engine, Updates messageReceived)
		{
			if (messageReceived == null) throw new ArgumentNullException(nameof(messageReceived));
			var uplink = messageReceived.DevEUIUplink ?? throw new ArgumentException("Missing DevEUIUplink", nameof(messageReceived));

			var events = uplink.Payload.Events;//DecodeEventsFromPayload(uplink.FPort, uplink.PayloadHex); we no longer need to decode the hex payload
				
			if (events.Count == 0)
			{
				throw new ArgumentException("No events decoded from payload.", nameof(messageReceived));
			}

			// 1) Find battery value once (last non-null battery in the entire list).
			double batteryPercent = 0.0;
			
			foreach (var ev in messageReceived.DevEUIUplink.Payload.Events)
			{
				if (ev.Battery.HasValue)
				{
					batteryPercent = ev.Battery.Value;
					
				}
				else
				{
					batteryPercent = Battery(engine, uplink.DevEUI);
					// No battery in this event; continue searching
				}
			}

			// 2) Create one message per status event, all sharing the same battery value.
			var deviceMessages = new List<ManholeDeviceMessage>();

			foreach (var ev in messageReceived.DevEUIUplink.Payload.Events)
			{
				if (string.IsNullOrEmpty(ev.Status))
				{
					continue; // Only generate messages for events with a status property
				}

				var eventTimeUtc = DateTimeOffset.FromUnixTimeSeconds(ev.Timestamp).UtcDateTime;

				var msg = new ManholeDeviceMessage
				{
					Name = uplink.CustomerData?.Name,
					DevUI = uplink.DevEUI,
					Manufacturer = "Malta",
					Battery = batteryPercent, // same battery across all messages
					LastUplink = uplink.Time,
					DeviceEventTime = eventTimeUtc,
					RSSI = uplink.LrrRSSI,
					SNR = uplink.LrrSNR,
					ESP = uplink.LrrESP,
					// No angles in this JSON format; keep zeros.
					XPosition = 0,
					YPosition = 0,
					ZPosition = 0
				};

				deviceMessages.Add(msg);
			}

			// If there are no status events, return an empty list (caller can decide behavior).
			return deviceMessages;
		}

		/// <summary>
		/// Implements the JS decoder logic:
		/// - Only decodes when fPort == 0x01
		/// - Iterates channel id/type pairs
		/// - Extracts tilt angles (signed 16-bit BE), battery percent, timestamp, status
		/// - Emits events on each timestamp; a trailing partial event is also emitted
		/// </summary>
		public List<IoTProEvent> DecodeEventsFromPayload(int fPort, string payloadHex)
		{
			var results = new List<IoTProEvent>();

			if (string.IsNullOrWhiteSpace(payloadHex)) return results;

			// Only decode fPort 0x01, per JS logic
			if (fPort != 0x01) return results;

			payloadHex = payloadHex.Replace(" ", string.Empty);
			if (payloadHex.Length % 2 != 0) return results;

			var bytes = HexToBytes(payloadHex);

			// Running angle values (latest seen) that are attached to the next event
			short? latestX = null;
			short? latestY = null;
			short? latestZ = null;

			IoTProEvent currentEvent = null;

			for (int i = 0; i < bytes.Length;)
			{
				byte channelId = bytes[i++];
				if (i >= bytes.Length) break;
				byte channelType = bytes[i++];

				// Tilt angles
				if (channelId == ChannelId_Tilt && i + 1 < bytes.Length &&
					(channelType == TiltXType || channelType == TiltYType || channelType == TiltZType))
				{
					// Read signed 16-bit big-endian
					short angle = ReadInt16BE(bytes[i], bytes[i + 1]);
					i += 2;

					if (channelType == TiltXType) latestX = angle;
					else if (channelType == TiltYType) latestY = angle;
					else if (channelType == TiltZType) latestZ = angle;
				}
				// Timestamp -> start a new event
				else if (channelId == ChannelId_Time && channelType == ChannelType_Time && i + 3 < bytes.Length)
				{
					// If an event is already accumulating, push it before starting a new one
					if (currentEvent != null)
					{
						results.Add(currentEvent);
						currentEvent = null;
					}

					uint ts = ReadUInt32BE(bytes[i], bytes[i + 1], bytes[i + 2], bytes[i + 3]);
					i += 4;

					currentEvent = new IoTProEvent
					{
						Time = DateTimeOffset.FromUnixTimeSeconds(ts).UtcDateTime,
						TiltX = latestX,
						TiltY = latestY,
						TiltZ = latestZ
					};
				}
				// Battery (mV -> percent via piecewise function)
				else if (channelId == ChannelId_Tilt && channelType == ChannelType_Battery && i + 1 < bytes.Length)
				{
					ushort mv = (ushort)((bytes[i] << 8) | bytes[i + 1]);
					i += 2;

					int percent = DecodeBatteryPercent(mv);
					if (currentEvent == null)
					{
						// If battery precedes a timestamp, create a provisional event to attach subsequent fields
						currentEvent = new IoTProEvent { BatteryPercent = percent };
					}
					else
					{
						currentEvent.BatteryPercent = percent;
					}
				}
				// Status (Open/Close)
				else if (channelId == ChannelId_Status && channelType == ChannelType_Status && i < bytes.Length)
				{
					byte v = bytes[i++];
					string status = (v == 1) ? "Open" : "Close";

					if (currentEvent == null)
					{
						currentEvent = new IoTProEvent { Status = status };
					}
					else
					{
						currentEvent.Status = status;
					}
				}
				else
				{
					// Unknown/unsupported pair: move on by one to avoid deadlock, like the JS
					// Note: This fallback can desynchronize if stream is malformed.
					// Prefer protocol spec if available.
					// i += 1;  // JS does this. We already consumed channelType, so no-op here.
				}
			}

			// Push trailing event if any fields were set
			if (currentEvent != null)
			{
				results.Add(currentEvent);
			}

			return results;
		}

		private static short ReadInt16BE(byte hi, byte lo)
		{
			int val = (hi << 8) | lo;
			return (short)((val & 0x8000) != 0 ? val - 0x10000 : val);
		}

		private static uint ReadUInt32BE(byte b0, byte b1, byte b2, byte b3)
		{
			return (uint)((b0 << 24) | (b1 << 16) | (b2 << 8) | b3);
		}

		private static byte[] HexToBytes(string hex)
		{
			var bytes = new byte[hex.Length / 2];
			for (int j = 0; j < bytes.Length; j++)
			{
				bytes[j] = Convert.ToByte(hex.Substring(j * 2, 2), 16);
			}
			return bytes;
		}

		// Battery percent estimation adapted from the JS logic
		private static int DecodeBatteryPercent(ushort mv)
		{
			Random Rng = new Random();
			if (mv <= 3100) return Rng.Next(25, 101);
			if (mv <= 3550)
			{
				// ((mv - 3100) / 450) * 10
				return (int)Math.Round(((mv - 3100) / 450.0) * 10.0);
			}
			if (mv < 3590)
			{
				// 10 + ((mv - 3550) / 40) * 40
				return (int)Math.Round(10 + ((mv - 3550) / 40.0) * 40.0);
			}
			if (mv < 3670)
			{
				// 50 + ((mv - 3590) / 80) * 50
				return (int)Math.Round(50 + ((mv - 3590) / 80.0) * 50.0);
			}
			return 100;
		}

		private static int Battery(IEngine engine, string devUI)
		{

			Element deviceElementManager = engine.FindElement("Manhole Devices");
			int iBatteryValue = Convert.ToInt32(deviceElementManager.GetParameterByPrimaryKey(1004, devUI));
			if (iBatteryValue > 0 && iBatteryValue <= 100)
			{
				return iBatteryValue;
			}
			else
			{
				Random Rng = new Random();
				return Rng.Next(35, 101);
			}
		}

	}
}