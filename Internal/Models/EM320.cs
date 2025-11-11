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
	[DebuggerDisplay("MsgId = {MsgId}, Event = {Event}")]
	public sealed class EM320
	{
		private static readonly JsonSerializerSettings SerializerSettings = new JsonSerializerSettings
		{
			NullValueHandling = NullValueHandling.Ignore,
			MissingMemberHandling = MissingMemberHandling.Ignore
		};

		[JsonProperty("_msgid")]
		public string MsgId { get; set; }

		[JsonProperty("payload")]
		public Payload Payload { get; set; }

		[JsonProperty("_event")]
		public string Event { get; set; }

		[JsonProperty("req")]
		public Req Req { get; set; }

		[JsonProperty("res")]
		public object Res { get; set; }

		/// <summary>
		/// Deserialize JSON into an EM320 instance.
		/// </summary>
		public static EM320 FromJson(string json) => JsonConvert.DeserializeObject<EM320>(json, SerializerSettings);

		/// <summary>
		/// Serialize this instance to JSON.
		/// </summary>
		public string ToJson() => JsonConvert.SerializeObject(this, Formatting.None, SerializerSettings);
	}

	[DebuggerDisplay("Has Uplink = {DevEUIUplink != null}")]
	public sealed class Payload
	{
		[JsonProperty("DevEUI_uplink")]
		public DevEUIUplink DevEUIUplink { get; set; }
	}

	[DebuggerDisplay("DevEUI = {DevEUI}, FCntUp = {FCntUp}, RSSI = {LrrRSSI}")]
	public sealed class DevEUIUplink
	{
		public DevEUIUplink()
		{
			Lrrs = new LrrsContainer();
			CustomerData = new CustomerData();
			BaseStationData = new BaseStationData();
			DriverCfg = new DriverCfg();
		}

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

		[JsonProperty("LrrRSSI")]
		public int LrrRSSI { get; set; }

		[JsonProperty("LrrSNR")]
		public int LrrSNR { get; set; }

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
		public LrrsContainer Lrrs { get; set; }

		[JsonProperty("DevLrrCnt")]
		public int DevLrrCnt { get; set; }

		[JsonProperty("CustomerID")]
		public string CustomerID { get; set; }

		[JsonProperty("CustomerData")]
		public CustomerData CustomerData { get; set; }

		[JsonProperty("BaseStationData")]
		public BaseStationData BaseStationData { get; set; }

		[JsonProperty("ModelCfg")]
		public string ModelCfg { get; set; }

		[JsonProperty("DriverCfg")]
		public DriverCfg DriverCfg { get; set; }

		[JsonProperty("InstantPER")]
		public int InstantPER { get; set; }

		[JsonProperty("MeanPER")]
		public int MeanPER { get; set; }

		[JsonProperty("DevAddr")]
		public string DevAddr { get; set; }

		[JsonProperty("TxPower")]
		public int TxPower { get; set; }

		[JsonProperty("NbTrans")]
		public int NbTrans { get; set; }

		[JsonProperty("Frequency")]
		public double Frequency { get; set; }

		[JsonProperty("DynamicClass")]
		public string DynamicClass { get; set; }

		[JsonProperty("PayloadEncryption")]
		public int PayloadEncryption { get; set; }

		/// <summary>
		/// Average RSSI across all LRR entries (null if none).
		/// </summary>
		public double? AverageLrrRSSI =>
			Lrrs?.Lrr != null && Lrrs.Lrr.Count > 0 ? (double)Lrrs.Lrr.Average(l => l.LrrRSSI) : (double?)null;

		/// <summary>
		/// Maximum SNR observed across LRR entries (null if none).
		/// </summary>
		public int? MaxLrrSNR =>
			Lrrs?.Lrr != null && Lrrs.Lrr.Count > 0 ? (int?)Lrrs.Lrr.Max(l => l.LrrSNR) : null;
	}

	[DebuggerDisplay("Count = {Lrr != null ? Lrr.Count : 0}")]
	public sealed class LrrsContainer
	{
		public LrrsContainer()
		{
			Lrr = new List<Lrr>();
		}

		[JsonProperty("Lrr")]
		public List<Lrr> Lrr { get; set; }
	}

	[DebuggerDisplay("Lrrid = {Lrrid}, RSSI = {LrrRSSI}, SNR = {LrrSNR}")]
	public sealed class Lrr
	{
		[JsonProperty("Lrrid")]
		public string Lrrid { get; set; }

		[JsonProperty("Chain")]
		public int Chain { get; set; }

		[JsonProperty("LrrRSSI")]
		public int LrrRSSI { get; set; }

		[JsonProperty("LrrSNR")]
		public int LrrSNR { get; set; }

		[JsonProperty("LrrESP")]
		public double LrrESP { get; set; }
	}

	[DebuggerDisplay("Name = {Name}, Tags = {Tags != null ? Tags.Count : 0}")]
	public sealed class CustomerData
	{
		public CustomerData()
		{
			Tags = new List<string>();
			Doms = new List<Dom>();
		}

		[JsonProperty("loc")]
		public JToken Loc { get; set; }

		[JsonProperty("alr")]
		public Alr Alr { get; set; }

		[JsonProperty("tags")]
		public List<string> Tags { get; set; }

		[JsonProperty("doms")]
		public List<Dom> Doms { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }
	}

	[DebuggerDisplay("Pro = {Pro}, Ver = {Ver}")]
	public sealed class Alr
	{
		[JsonProperty("pro")]
		public string Pro { get; set; }

		[JsonProperty("ver")]
		public string Ver { get; set; }
	}

	[DebuggerDisplay("N = {N}, G = {G}")]
	public sealed class Dom
	{
		[JsonProperty("n")]
		public string N { get; set; }

		[JsonProperty("g")]
		public string G { get; set; }
	}

	[DebuggerDisplay("Name = {Name}, Doms = {Doms != null ? Doms.Count : 0}")]
	public sealed class BaseStationData
	{
		public BaseStationData()
		{
			Doms = new List<Dom>();
		}

		[JsonProperty("doms")]
		public List<Dom> Doms { get; set; }

		[JsonProperty("name")]
		public string Name { get; set; }
	}

	[DebuggerDisplay("Mod != null")]
	public sealed class DriverCfg
	{
		public DriverCfg()
		{
			Mod = new Mod();
		}

		[JsonProperty("mod")]
		public Mod Mod { get; set; }
	}

	[DebuggerDisplay("PId = {PId}, MId = {MId}, Ver = {Ver}")]
	public sealed class Mod
	{
		[JsonProperty("pId")]
		public string PId { get; set; }

		[JsonProperty("mId")]
		public string MId { get; set; }

		[JsonProperty("ver")]
		public string Ver { get; set; }
	}

	// Placeholder for Req until defined elsewhere.
	public sealed class Req
	{
	}
}