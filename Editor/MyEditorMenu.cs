public static class MyEditorMenu
{
	[Menu("Editor", "ZipussLocomotion/My Menu Option")]
	public static void OpenMyMenu()
	{
		EditorUtility.DisplayDialog("It worked!", "This is being called from your library's editor code!");
	}
}
