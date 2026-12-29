using System.Text;

using AnWaEPlaner.ManualBuilder;

// dotnet run --project src/AnWaEPlaner.ManualBuilder -- docs/manual
if (args is not [string folder] || !File.Exists(Path.Combine(folder, ManualPage.SourceFile)))
{
    Console.Error.WriteLine($"Usage: ManualBuilder <folder with {ManualPage.SourceFile}>");
    return 1;
}

string page = ManualPage.Create(File.ReadAllText(Path.Combine(folder, ManualPage.SourceFile)));
File.WriteAllText(Path.Combine(folder, ManualPage.PageFile), page.ReplaceLineEndings("\r\n"), new UTF8Encoding(false));
Console.WriteLine($"{ManualPage.PageFile} written.");
return 0;
