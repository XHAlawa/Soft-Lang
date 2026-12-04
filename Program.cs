using System.CommandLine;
using Soft.Compiler.CLI;

var rootCommand = new RootCommand("Soft - TypeScript-first framework compiler");


var newCommand = new NewCommand();
rootCommand.AddCommand(newCommand);


var devCommand = new DevCommand();
rootCommand.AddCommand(devCommand);


var buildCommand = new BuildCommand();
rootCommand.AddCommand(buildCommand);


var cleanCommand = new CleanCommand();
rootCommand.AddCommand(cleanCommand);


var parseCommand = new ParseCommand();
rootCommand.AddCommand(parseCommand);


var addCommand = new AddCommand();
rootCommand.AddCommand(addCommand);


var fixCommand = new FixCommand();
rootCommand.AddCommand(fixCommand);

return await rootCommand.InvokeAsync(args);
