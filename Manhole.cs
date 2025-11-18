using System;
using Manhole.Internal.Converters;
using Manhole.Internal.InterApp;
using Manhole.Internal.InterApp.Messages;
using Manhole.Internal.Models;
using Skyline.DataMiner.Automation;
using Skyline.DataMiner.Core.InterAppCalls.Common.CallBulk;
using Skyline.DataMiner.Net.Apps.UserDefinableApis;
using Skyline.DataMiner.Net.Apps.UserDefinableApis.Actions;
using Skyline.DataMiner.Utils.SecureCoding.SecureSerialization.Json.Newtonsoft;

namespace Manhole
{
	/// <summary>
	/// Represents a DataMiner user-defined API.
	/// </summary>
	public class Script
	{
		ManholeDeviceMessage messageToElement = new ManholeDeviceMessage();
		/// <summary>
		/// The API trigger.
		/// </summary>
		/// <param name="engine">Link with SLAutomation process.</param>
		/// <param name="requestData">Holds the API request data.</param>
		/// <returns>An object with the script API output data.</returns>
		[AutomationEntryPoint(AutomationEntryPointType.Types.OnApiTrigger)]
		public ApiTriggerOutput OnApiTrigger(IEngine engine, ApiTriggerInput requestData)
		{

			try
			{
				var method = requestData.RequestMethod;
				var route = requestData.Route;
				var body = requestData.RawBody;
				engine.Log("Route is:" + route);
				engine.Log("Body is:"+body);
				engine.Log("others is:" + requestData.Parameters);
				engine.Log("others is:" + requestData.Context);
				// Validate request method
				if (method != RequestMethod.Post)
				{
					engine.Log($"User Defined API|Request not allowed: {method}");
					return new ApiTriggerOutput
					{
						ResponseBody = "Request not allowed.",
						ResponseCode = (int)StatusCode.MethodNotAllowed,
					};
				}

				if (String.IsNullOrWhiteSpace(body) || body == "{}")
				{
					engine.Log($"User Defined API|Empty body: {requestData.RawBody}");
					return new ApiTriggerOutput
					{
						ResponseBody = "Empty body.",
						ResponseCode = (int)StatusCode.BadRequest,
					};
				}

				Updates receivedMessage = SecureNewtonsoftDeserialization.DeserializeObject<Updates>(body);

				if (receivedMessage.DevEUIUplink.CustomerData.Name.Contains("EM32"))
				{
					EM320Mapping mapping = new EM320Mapping();
					messageToElement = mapping.EM320Decoder(receivedMessage);
					engine.Log($"User Defined API|Received device update for DevUI: {messageToElement.DevUI}, Battery: {messageToElement.Battery}, Last Uplink: {messageToElement.LastUplink}, X: {messageToElement.XPosition}, Y: {messageToElement.YPosition}, Z: {messageToElement.ZPosition}");

				}
				else
				{
					IOTProMapping mapping = new IOTProMapping();
					messageToElement = mapping.IoTProDecoder(receivedMessage);
					engine.Log($"User Defined API|Received device update for IoTProDecoder: {messageToElement.DevUI}, Battery: {messageToElement.Battery}, Last Uplink: {messageToElement.LastUplink}, X: {messageToElement.XPosition}, Y: {messageToElement.YPosition}, Z: {messageToElement.ZPosition}");

				}




				//Forward device update to element manager
				FowardDeviceUpdate(engine, messageToElement);

				return new ApiTriggerOutput
					{
						ResponseBody = $"Received {method} request for route: '{route}' with body: '{body}'",
						ResponseCode = (int)StatusCode.Ok,
					};
			}
			catch (Exception ex)
			{
				engine.Log("Exception: " + ex);
				return new ApiTriggerOutput
				{
					ResponseBody = $"Something wrong happened processing the request. Contact DataMiner team for more information.",
					ResponseCode = (int)StatusCode.InternalServerError,
				};
			}


		}

		private static void FowardDeviceUpdate(IEngine engine, ManholeDeviceMessage deviceMessage)
		{
			Element deviceElementManager = engine.FindElement("Manhole Devices");
			IInterAppCall interAppCall = InterAppCallFactory.CreateNew();

			interAppCall.Messages.Add(deviceMessage);
			interAppCall.Send(engine.GetUserConnection(), deviceElementManager.DmaId, deviceElementManager.ElementId, 9000000, InterAppHelper.KnownTypes);
		}

	}
}