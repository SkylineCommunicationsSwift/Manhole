namespace Manhole.Internal.InterApp
{
	using System;
	using System.Collections.Generic;
	using Manhole.Internal.InterApp.Messages;

	public class InterAppHelper
	{
		private static readonly List<Type> KnownTypesValue = new List<Type>
		{
			typeof(ManholeDeviceMessage),
		};

		public static List<Type> KnownTypes => KnownTypesValue;
	}
}
