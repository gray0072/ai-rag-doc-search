using System.Text;
using DocSearch.Lab;

Console.OutputEncoding = Encoding.UTF8;
Console.InputEncoding = Encoding.UTF8;

return await LabCli.Create(Console.Out, Console.Error).Parse(args).InvokeAsync().ConfigureAwait(false);
