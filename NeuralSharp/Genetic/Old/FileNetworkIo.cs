using System.Text.Json;
using NeuralSharp.Serialization;

namespace NeuralSharp.Genetic;

public class FileNetworkIo : INeuralNetworkIo
{
    private readonly string _filename;

    public FileNetworkIo(string filename)
    {
        _filename = filename;
    }

    public async Task<NeuralNetworkData?> Load()
    {
        try
        {
            return JsonSerializer.Deserialize<NeuralNetworkData>(await File.ReadAllTextAsync(_filename));
        }
        catch
        {
            return null;
        }
    }

    public async Task Save(NeuralNetworkData network)
    {
        await File.WriteAllTextAsync(_filename, JsonSerializer.Serialize(network));
    }
}