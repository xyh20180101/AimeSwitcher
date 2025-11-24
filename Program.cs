using AimeSwitcher;
using YamlDotNet.Serialization;

var deserializer = new StaticDeserializerBuilder(new YamlDotNet.Static.StaticContext()).Build();

var config = deserializer.Deserialize<Config>(File.ReadAllText("config.yaml"));

Console.WriteLine("AimeFile:");
Console.WriteLine(config.AimeFile);
Console.WriteLine("Mappings:");
foreach (var configMapping in config.Mappings)
{
    Console.WriteLine($"{configMapping.Key}:{configMapping.Value}");
}

HookHelper.SetHook(config);
HookHelper.LongPress += async vkCode =>
{
    if (config.Mappings.TryGetValue(vkCode, out var aimeCode))
    {
        var dir = Path.GetDirectoryName(config.AimeFile);
        if (!Directory.Exists(dir))
        {
            Directory.CreateDirectory(dir);
        }
        File.WriteAllText(config.AimeFile, aimeCode);
        Console.WriteLine($"set {config.AimeFile} => {aimeCode}");

        await Task.Delay(100);
        HookHelper.SendKey(0x0D, true);
        await Task.Delay(2000);
        HookHelper.SendKey(0x0D, false);
    }
};

Console.CancelKeyPress += (_, _) =>
{
    HookHelper.Unhook();
    Environment.Exit(0);
};

HookHelper.Loop();

[YamlSerializable]
public class Config
{
    public string AimeFile { get; set; }

    public int LongPressDuration { get; set; }

    public Dictionary<int, string> Mappings { get; set; }
}