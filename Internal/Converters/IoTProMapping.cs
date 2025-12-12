namespace Manhole.Internal.Converters
{
	using System;
	using System.Collections.Generic;
	using Manhole.Internal.InterApp.Messages;
	using Manhole.Internal.Models;

	/// <summary>
	/// Decodes IoT Pro multi-event tilt payloads.
	/// Example:
	/// 0FAA000D 1F426893151C 0FC8FFFB 0FC9000A 0FCA005A 1F426893152F 0FC8000C 0FC9000C 0FCA005B
	/// Tags:
	///  AppID: 0x0FAA (2 bytes value)
	///  Time : 0x1F42 (4 bytes UNIX epoch seconds)
	///  TiltX: 0x0FC8 (2 bytes signed)
	///  TiltY: 0x0FC9 (2 bytes signed)
	///  TiltZ: 0x0FCA (2 bytes signed)
	///  Volt : 0x0FA2 (2 bytes unsigned, optional, mV)
	/// </summary>
	public class IOTProMapping
	{
		private const ushort Tag_AppId = 0x0FAA;
		private const ushort Tag_Time = 0x1F42;
		private const ushort Tag_TiltX = 0x0FC8;
		private const ushort Tag_TiltY = 0x0FC9;
		private const ushort Tag_TiltZ = 0x0FCA;
		private const ushort Tag_Voltage = 0x0FA2;

		public sealed class IoTProEvent
		{
			public DateTime Time { get; set; }
			public short TiltX { get; set; }
			public short TiltY { get; set; }
			public short TiltZ { get; set; }
			public ushort? VoltageMv { get; set; }
		}

		public sealed class IoTProDecodedPayload
		{
			public ushort AppId { get; set; }
			public List<IoTProEvent> Events { get; } = new List<IoTProEvent>();
		}

		public List<ManholeDeviceMessage> IoTProDecoder(Updates messageReceived)
		{
			if (messageReceived == null) throw new ArgumentNullException(nameof(messageReceived));

			List<ManholeDeviceMessage> deviceMessages = new List<ManholeDeviceMessage>();
			var uplink = messageReceived.DevEUIUplink ?? throw new ArgumentException("Missing DevEUIUplink", nameof(messageReceived));

			var decoded = DecodePayloadMultiEvent(uplink.PayloadHex);
			if (decoded.Events.Count == 0)
			{
				throw new ArgumentException("No events decoded from payload.", nameof(messageReceived));
			}

			foreach (var ev in decoded.Events)
			{
				var deviceMessage = new ManholeDeviceMessage
				{
					Name = uplink.CustomerData?.Name,
					DevUI = uplink.DevEUI,
					Manufacturer = "Malta",
					Battery = ev.VoltageMv.HasValue ? ConvertMillivoltsToPercent(ev.VoltageMv.Value) : 0.0,
					LastUplink = uplink.Time,
					DeviceEventTime = ev.Time,
					RSSI = uplink.LrrRSSI,
					SNR = uplink.LrrSNR,
					ESP = uplink.LrrESP,
					XPosition = ev.TiltX,
					YPosition = ev.TiltY,
					ZPosition = ev.TiltZ,
				};
				deviceMessages.Add(deviceMessage);
			}

			return deviceMessages;
		}

		public IoTProDecodedPayload DecodePayloadMultiEvent(string payloadHex)
		{
			if (string.IsNullOrWhiteSpace(payloadHex))
				throw new ArgumentException("Payload cannot be null/empty.", nameof(payloadHex));

			payloadHex = payloadHex.Replace(" ", string.Empty);
			if (payloadHex.Length % 2 != 0)
				throw new ArgumentException("Invalid hex length.", nameof(payloadHex));

			var bytes = HexToBytes(payloadHex);
			int i = 0;
			var result = new IoTProDecodedPayload();

			// Expect AppID first.
			if (bytes.Length < 4) throw new ArgumentException("Payload too short.");
			ushort firstTag = ReadUInt16BE(bytes, ref i);
			if (firstTag != Tag_AppId) throw new ArgumentException($"Unexpected first tag 0x{firstTag:X4} (expected 0x{Tag_AppId:X4}).");
			result.AppId = ReadUInt16BE(bytes, ref i);

			IoTProEvent current = null;

			while (i < bytes.Length)
			{
				ushort tag = ReadUInt16BE(bytes, ref i);
				switch (tag)
				{
					case Tag_Time:
						if (i + 4 > bytes.Length) throw new ArgumentException("Incomplete time field.");
						uint unix = ReadUInt32BE(bytes, ref i);
						current = new IoTProEvent
						{
							Time = DateTimeOffset.FromUnixTimeSeconds(unix).UtcDateTime
						};
						result.Events.Add(current);
						break;

					case Tag_TiltX:
						EnsureEvent(current, tag);
						current.TiltX = ReadInt16BE(bytes, ref i);
						break;

					case Tag_TiltY:
						EnsureEvent(current, tag);
						current.TiltY = ReadInt16BE(bytes, ref i);
						break;

					case Tag_TiltZ:
						EnsureEvent(current, tag);
						current.TiltZ = ReadInt16BE(bytes, ref i);
						break;

					case Tag_Voltage:
						EnsureEvent(current, tag);
						current.VoltageMv = ReadUInt16BE(bytes, ref i);
						break;

					default:
						// Unknown tag: cannot determine size -> abort to prevent misalignment.
						throw new ArgumentException($"Unknown tag encountered: 0x{tag:X4}");
				}
			}

			return result;
		}

		private static void EnsureEvent(IoTProEvent current, ushort tag)
		{
			if (current == null)
				throw new ArgumentException($"Tag 0x{tag:X4} encountered before a time event was started.");
		}

		private static byte[] HexToBytes(string hex)
		{
			var bytes = new byte[hex.Length / 2];
			for (int j = 0; j < bytes.Length; j++)
				bytes[j] = Convert.ToByte(hex.Substring(j * 2, 2), 16);
			return bytes;
		}

		private static ushort ReadUInt16BE(byte[] src, ref int index)
		{
			if (index + 2 > src.Length) throw new ArgumentException("Unexpected end (UInt16).");
			ushort value = (ushort)((src[index] << 8) | src[index + 1]);
			index += 2;
			return value;
		}

		private static short ReadInt16BE(byte[] src, ref int index)
		{
			return unchecked((short)ReadUInt16BE(src, ref index));
		}

		private static uint ReadUInt32BE(byte[] src, ref int index)
		{
			if (index + 4 > src.Length) throw new ArgumentException("Unexpected end (UInt32).");
			uint value = (uint)((src[index] << 24) | (src[index + 1] << 16) | (src[index + 2] << 8) | src[index + 3]);
			index += 4;
			return value;
		}

		private static double ConvertMillivoltsToPercent(ushort mv)
		{
			// Piecewise estimation:
			// <= 3100 mV : 0%
			// <= 3550 mV : 10%
			// <  3590 mV : 50%
			// >= 3590 mV : 100% (assumed upper bucket)
			if (mv <= 3100) return 0.0;
			if (mv <= 3550) return 10.0;
			if (mv < 3590) return 50.0;
			return 100.0;
		}
	}
}
