Set sh = CreateObject("WScript.Shell")
dir = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)
arg = "olk:show"
If WScript.Arguments.Count > 0 Then arg = WScript.Arguments(0)
sh.Run """" & dir & "\focus-outlook.exe"" """ & arg & """", 0, False
