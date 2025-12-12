namespace Manhole.Internal.Models
{
	using System;
	using System.Collections.Generic;
	using System.Diagnostics;
	using System.Linq;	
	using Newtonsoft.Json;
	using Newtonsoft.Json.Linq;
	

	/// <summary>
	/// Root model for EM320 incoming message.
	/// </summary>
	
	public sealed class Updates
	{
		
		
			[JsonProperty("DevEUI_uplink")]
			public DevEUIUplinkPayload DevEUIUplink { get; set; }
		

		
	}

	public sealed class DevEUIUplinkPayload
	{
		[JsonProperty("Time")]
		public DateTime Time { get; set; }

		[JsonProperty("DevEUI")]
		public string DevEUI { get; set; }

		[JsonProperty("FPort")]
		public int FPort { get; set; }

		[JsonProperty("FCntUp")]
		public int FCntUp { get; set; }

		[JsonProperty("LostUplinksAS")]
		public int LostUplinksAS { get; set; }

		[JsonProperty("ADRbit")]
		public int ADRbit { get; set; }

		[JsonProperty("MType")]
		public int MType { get; set; }

		[JsonProperty("FCntDn")]
		public int FCntDn { get; set; }

		[JsonProperty("payload_hex")]
		public string PayloadHex { get; set; }

		[JsonProperty("mic_hex")]
		public string MicHex { get; set; }

		[JsonProperty("Lrcid")]
		public string Lrcid { get; set; }

		// Provided JSON uses decimals (e.g. -107.0), keep as double for safety.
		[JsonProperty("LrrRSSI")]
		public double LrrRSSI { get; set; }

		[JsonProperty("LrrSNR")]
		public double LrrSNR { get; set; }

		[JsonProperty("LrrESP")]
		public double LrrESP { get; set; }

		[JsonProperty("SpFact")]
		public int SpFact { get; set; }

		[JsonProperty("SubBand")]
		public string SubBand { get; set; }

		[JsonProperty("Channel")]
		public string Channel { get; set; }

		[JsonProperty("Lrrid")]
		public string Lrrid { get; set; }

		[JsonProperty("Late")]
		public int Late { get; set; }

		[JsonProperty("LrrLAT")]
		public double LrrLAT { get; set; }

		[JsonProperty("LrrLON")]
		public double LrrLON { get; set; }

		[JsonProperty("Lrrs")]
		public LrrsContainerPayload Lrrs { get; set; }

		[JsonProperty("DevLrrCnt")]
		public int DevLrrCnt { get; set; }

		[JsonProperty("CustomerID")]
		public string CustomerID { get; set; }

		[JsonProperty("CustomerData")]
		public CustomerDataPayload CustomerData { get; set; }

		[JsonProperty("BaseStationData")]
		public BaseStationDataPayload BaseStationData { get; set; }

		[JsonProperty("ModelCfg")]
		public string ModelCfg { get; set; }

		[JsonProperty("DriverCfg")]
		public DriverCfgPayload DriverCfg { get; set; }

		[JsonProperty("InstantPER")]
		public double InstantPER { get; set; }

		[JsonProperty("MeanPER")]
		public double MeanPER { get; set; }

		[JsonProperty("DevAddr")]
		public string DevAddr { get; set; }

		[JsonProperty("TxPower")]
		public double TxPower { get; set; }

		[JsonProperty("NbTrans")]
		public int NbTrans { get; set; }

		[JsonProperty("Frequency")]
		public double Frequency { get; set; }

		[JsonProperty("DynamicClass")]
		public string DynamicClass { get; set; }

		[JsonProperty("PayloadEncryption")]
		public int PayloadEncryption { get; set; }

		[JsonProperty("Payload")]
		public PayloadEventsContainer Payload { get; set; }
	}

	public sealed class LrrsContainerPayload
	{
		[JsonProperty("Lrr")]
		public List<LrrPayload> Lrr { get; set; }
	}

	public sealed class LrrPayload
	{
		[JsonProperty("Lrrid")]
		public string Lrrid { get; set; }

		[JsonProperty("Chain")]
		public int Chain { get; set; }

		[JsonProperty("LrrRSSI")]
		public double LrrRSSI { get; set; }

		[JsonProperty("LrrSNR")]
		public double LrrSNR { get; set; }

		[JsonProperty("LrrESP")]
		public double LrrESP { get; set; }
	}

	public sealed class CustomerDataPayload
	{
		[JsonProperty("loc")]
		public object Loc { get; set; }

		[JsonProperty("alr")]
		public AlrPayload Alr { get; set; }

		[JsonProperty("tags")]
		public List<string> Tags { get; set; }

		[JsonProperty("doms")]
		public List<DomPayload> Doms { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }
	}

	public sealed class AlrPayload
	{
		[JsonProperty("pro")]
		public string Pro { get; set; }

		[JsonProperty("ver")]
		public string Ver { get; set; }
	}

	public sealed class DomPayload
	{
		[JsonProperty("n")]
		public string N { get; set; }

		[JsonProperty("g")]
		public string G { get; set; }
	}

	public sealed class BaseStationDataPayload
	{
		[JsonProperty("doms")]
		public List<DomPayload> Doms { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }
	}

	public sealed class DriverCfgPayload
	{
		[JsonProperty("mod")]
		public ModPayload Mod { get; set; }

		[JsonProperty("app")]
		public AppPayload App { get; set; }
	}

	public sealed class ModPayload
	{
		[JsonProperty("pId")]
		public string PId { get; set; }

		[JsonProperty("mId")]
		public string MId { get; set; }

		[JsonProperty("ver")]
		public string Ver { get; set; }
	}

	public sealed class AppPayload
	{
		[JsonProperty("pId")]
		public string PId { get; set; }

		[JsonProperty("mId")]
		public string MId { get; set; }

		[JsonProperty("ver")]
		public string Ver { get; set; }
	}

	public sealed class PayloadEventsContainer
	{
		[JsonProperty("events")]
		public List<PayloadEventItem> Events { get; set; } = new List<PayloadEventItem>();
	}

	public sealed class PayloadEventItem
	{
		// UNIX timestamp (seconds). Use long to be safe.
		[JsonProperty("timestamp")]
		public long Timestamp { get; set; }

		// Optional fields per item.
		[JsonProperty("status")]
		public string Status { get; set; }

		[JsonProperty("battery")]
		public int? Battery { get; set; }
	}

}