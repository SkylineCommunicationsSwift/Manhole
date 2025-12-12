namespace Manhole.Internal.InterApp.Messages
{
	using System;
	using Newtonsoft.Json;
	using Skyline.DataMiner.Core.InterAppCalls.Common.CallSingle;

	public class ManholeDeviceMessage : Message
	{
		[JsonProperty("Name")]
		public string Name { get; set; }

		[JsonProperty("DevUI")]
		public string DevUI { get; set; }

		[JsonProperty("Manufacturer")]
		public string Manufacturer { get; set; }

		[JsonProperty("Battery")]
		public double Battery { get; set; }

		[JsonProperty("Last Uplink")]
		public DateTime LastUplink { get; set; }

		[JsonProperty("Device Event Time")]
		public DateTime DeviceEventTime { get; set; }

		[JsonProperty("RSSI")]
		public double RSSI { get; set; }

		[JsonProperty("SNR")]
		public double SNR { get; set; }

		[JsonProperty("ESP")]
		public double ESP { get; set; }

		[JsonProperty("X position")]
		public double XPosition { get; set; }

		[JsonProperty("Y position")]
		public double YPosition { get; set; }

		[JsonProperty("Z position")]
		public double ZPosition { get; set; }

	}
}
