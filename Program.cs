using System.Text.Json;
using CommandLine;

namespace Kvp;

class Program
{
    private const string DefaultDatabase = "kvp.db";

    [Verb("get", HelpText = "Retrieves a value by key.")]
    public class GetOptions
    {
        [Value(0, Required = true, HelpText = "The key to retrieve.")]
        public string Key { get; set; }

        [Option('d', "db", Default = DefaultDatabase, HelpText = "Specify database file.")]
        public string DbFile { get; set; }
    }

    [Verb("set", HelpText = "Sets a key-value pair.")]
    public class SetOptions
    {
        [Value(0, Required = true, HelpText = "The key to set.")]
        public string Key { get; set; }

        [Value(1, Required = true, HelpText = "The value to associate with the key.")]
        public string Value { get; set; }

        [Option('d', "db", Default = DefaultDatabase, HelpText = "Specify database file.")]
        public string DbFile { get; set; }
    }

    [Verb("delete", HelpText = "Deletes a key-value pair.")]
    public class DeleteOptions
    {
        [Value(0, Required = true, HelpText = "The key to delete.")]
        public string Key { get; set; }

        [Option('d', "db", Default = DefaultDatabase, HelpText = "Specify database file.")]
        public string DbFile { get; set; }
    }

    static int Main(string[] args)
    {
        if (args.Length == 0)
        {
            PrintUsage();
            return 4;
        }
        
        var parser = new Parser(config => config.HelpWriter = null);
        
        return parser.ParseArguments<GetOptions, SetOptions, DeleteOptions>(args)
            .MapResult(
                (GetOptions opts) => HandleGet(opts.Key, opts.DbFile),
                (SetOptions opts) => HandleSet(opts.Key, opts.Value, opts.DbFile),
                (DeleteOptions opts) => HandleDelete(opts.Key, opts.DbFile),
                errs => 4 // Exit code for invalid arguments
            );
    }

    static int HandleGet(string key, string dbFile)
    {
        var db = LoadDatabase(dbFile, out int errorCode);
        if (errorCode != 0)
        {
            return errorCode;
        }

        if (db.ContainsKey(key))
        {
            Console.WriteLine(db[key]);
        }
        return 0;
    }

    static int HandleSet(string key, string value, string dbFile)
    {
        var db = LoadDatabase(dbFile, out int errorCode, createIfNotExists: true);
        if (errorCode != 0 && errorCode != 1)
        {
            return errorCode;
        }
        if (db == null)
        {
            db = new Dictionary<string, string>();
        }

        db[key] = value;
        return SaveDatabase(dbFile, db);
    }

    static int HandleDelete(string key, string dbFile)
    {
        var db = LoadDatabase(dbFile, out int errorCode, createIfNotExists: true);
        if (errorCode != 0 && errorCode != 1)
        {
            return errorCode;
        }
        if (db == null)
        {
            db = new Dictionary<string, string>();
        }

        if (db.ContainsKey(key))
        {
            db.Remove(key);
            return SaveDatabase(dbFile, db);
        }

        return 0;
    }

    static Dictionary<string, string> LoadDatabase(string dbFile, out int errorCode, bool createIfNotExists = false)
    {
        errorCode = 0;

        try
        {
            if (!File.Exists(dbFile))
            {
                if (createIfNotExists)
                {
                    return new Dictionary<string, string>();
                }
                else
                {
                    Console.Error.WriteLine($"Error: Database file '{dbFile}' does not exist");
                    errorCode = 1;
                    return null;
                }
            }

            var json = File.ReadAllText(dbFile);
            if (string.IsNullOrWhiteSpace(json))
            {
                return new Dictionary<string, string>();
            }

            return JsonSerializer.Deserialize<Dictionary<string, string>>(json)
                   ?? new Dictionary<string, string>();
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: Permission denied when accessing '{dbFile}'");
            errorCode = 2;
            return null;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error: I/O error when reading '{dbFile}': {ex.Message}");
            errorCode = 3;
            return null;
        }
        catch (JsonException)
        {
            Console.Error.WriteLine($"Error: Database file '{dbFile}' contains invalid JSON");
            errorCode = 3;
            return null;
        }
    }

    static int SaveDatabase(string dbFile, Dictionary<string, string> db)
    {
        try
        {
            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };
            var json = JsonSerializer.Serialize(db, options);
            File.WriteAllText(dbFile, json);
            return 0;
        }
        catch (UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Error: Permission denied when writing to '{dbFile}'");
            return 2;
        }
        catch (IOException ex)
        {
            Console.Error.WriteLine($"Error: I/O error when writing to '{dbFile}': {ex.Message}");
            return 3;
        }
    }
    
    static void PrintUsage()
    {
        Console.WriteLine("kvp - Key-Value Pair Database CLI");
        Console.WriteLine();
        Console.WriteLine("Usage:");
        Console.WriteLine("  kvp get <key> [--db <database>]");
        Console.WriteLine("  kvp set <key> <value> [--db <database>]");
        Console.WriteLine("  kvp delete <key> [--db <database>]");
        Console.WriteLine("  kvp help");
        Console.WriteLine();
        Console.WriteLine("Options:");
        Console.WriteLine("  --db, -d <database>  Specify database file (default: kvp.db)");
        Console.WriteLine();
        Console.WriteLine("Exit codes:");
        Console.WriteLine("  0 - Success");
        Console.WriteLine("  1 - Database file not found (for read operations)");
        Console.WriteLine("  2 - Permission denied");
        Console.WriteLine("  3 - I/O error or invalid file content");
        Console.WriteLine("  4 - Invalid command or arguments");
        Console.WriteLine();
        Console.WriteLine("Examples:");
        Console.WriteLine("  kvp set name John");
        Console.WriteLine("  kvp get name");
        Console.WriteLine("  kvp delete name");
        Console.WriteLine("  kvp set age 30 --db users.db");
        Console.WriteLine("  kvp get age -d users.db");
    }
}
