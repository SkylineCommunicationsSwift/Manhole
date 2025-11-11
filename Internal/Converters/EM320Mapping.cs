namespace Manhole.Internal.Converters
{
	using System;
	using Manhole.Internal.InterApp.Messages;
	using Manhole.Internal.Models;
	/// <summary>
	/// Provides decoding logic for Milesight EM320 tilt payloads.
	/// Raw frame example (hex, no spaces): 01756403d498fd44ff6b22
	/// Layout (byte pairs):
	///  0-1 : 01 75  -> (Device / header - ignored here)
	///  2   : 64     -> Battery (%)
	///  3-4 : 03 d4  -> Tilt frame identifier (ignored)
	///  5-6 : 98 fd  -> X angle (little-endian => fd98)
	///  7-8 : 44 ff  -> Y angle (little-endian => ff44)
	///  9-10: 6b 22  -> Z angle (little-endian => 226b)
	/// Angle formula: ((rawSigned - thresholdBit) / 2) * 0.01
	/// thresholdBit = rawSigned & 0x01; thresholdBit==1 => "trigger" else "normal"
	/// </summary>

	public class EM320Mapping
	{
		public class PayloadMilesightValues
		{
			public double Battery { get; set; }

			public double AngleX { get; set; }

			public double AngleY { get; set; }

			public double AngleZ { get; set; }

			public string ThresholdX { get; set; }

			public string ThresholdY { get; set; }

			public string ThresholdZ { get; set; }
		}

		public ManholeDeviceMessage EM320Decoder(EM320 messageReceived)
		{
			// Assuming some logic to decode the message and create a ManholeDeviceMessage
			// This is a placeholder implementation
			if (messageReceived == null)
			{
				throw new ArgumentNullException(nameof(messageReceived));
			}

			PayloadMilesightValues devicePayload = DecodePayload(messageReceived.Payload.DevEUIUplink.PayloadHex);

			var deviceMessage = new ManholeDeviceMessage
			{
				Name = messageReceived.Payload.DevEUIUplink.CustomerData.Name,
				DevUI = messageReceived.Payload.DevEUIUplink.DevEUI,
				Manufacturer = "Milesight",
				Battery = devicePayload.Battery,
				LastUplink = messageReceived.Payload.DevEUIUplink.Time,
				RSSI = messageReceived.Payload.DevEUIUplink.LrrRSSI,
				SNR = messageReceived.Payload.DevEUIUplink.LrrSNR,
				ESP = messageReceived.Payload.DevEUIUplink.LrrESP,
				XPosition = devicePayload.AngleX,
				YPosition = devicePayload.AngleY,
				ZPosition = devicePayload.AngleZ,
			};

			return deviceMessage;
		}

		public PayloadMilesightValues DecodePayload(string payloadHex)
		{
			var payloadValues = new PayloadMilesightValues();
			string sThresholdX;
			string sThresholdY;
			string sThresholdZ;

			if (string.IsNullOrEmpty(payloadHex) || payloadHex.Length < 22)
			{
				throw new ArgumentException("Invalid payload hex string.", nameof(payloadHex));
			}
			// Decode battery level (example: first two characters)
			payloadValues.Battery = Convert.ToInt32(payloadHex.Substring(5, 2), 16);
			// Decode angles (example: next six characters)
			payloadValues.AngleX = ConvertHexToSignedInt(payloadHex.Substring(11, 4), out sThresholdX);
			payloadValues.AngleY = ConvertHexToSignedInt(payloadHex.Substring(15, 4), out sThresholdY);
			payloadValues.AngleZ = ConvertHexToSignedInt(payloadHex.Substring(19, 4), out sThresholdZ);
			// Decode thresholds (example: last four characters)
			payloadValues.ThresholdX = sThresholdX;
			payloadValues.ThresholdY = sThresholdY;
			payloadValues.ThresholdZ = sThresholdZ;
			return payloadValues;
		}

		private double ConvertHexToSignedInt(string hex, out string threshold)
		{
			// Convert hex string to signed short
			short raw = (short)((Convert.ToByte(hex.Substring(2, 2), 16) << 8) | Convert.ToByte(hex.Substring(0, 2), 16));

			// Apply tilt formula
			double tilt = raw / 2.0 * 0.01;

			// Check bit 0 status
			threshold = (raw & 0x01) != 0 ? "trigger" : "normal";

			return tilt;
		}
	}
}