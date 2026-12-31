namespace Demo.Core
{
	public static class TextTools
	{
		public static string Shorten(string text, int length)
		{
			if (text == null || text.Length <= length)
			{
				return text;
			}
			return text.Substring(0, length) + "...";
		}
	}
}
