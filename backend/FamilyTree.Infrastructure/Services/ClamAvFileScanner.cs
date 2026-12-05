using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;
using FamilyTree.Application.Interfaces;
using Microsoft.Extensions.Configuration;

namespace FamilyTree.Infrastructure.Services;

public sealed class ClamAvFileScanner : IFileScanner
{
    private readonly IConfiguration _configuration;

    public ClamAvFileScanner(IConfiguration configuration) => _configuration = configuration;

    public async Task<FileScanResult> ScanAsync(Stream content, CancellationToken cancellationToken = default)
    {
        var section = _configuration.GetSection("MalwareScanning:ClamAv");
        var host = section["Host"];
        if (string.IsNullOrWhiteSpace(host))
            throw new InvalidOperationException("Malware scanning is required but ClamAV is not configured.");

        var port = section.GetValue<int?>("Port") ?? 3310;
        using var client = new TcpClient();
        await client.ConnectAsync(host, port, cancellationToken);
        await using var network = client.GetStream();
        await network.WriteAsync(Encoding.ASCII.GetBytes("zINSTREAM\0"), cancellationToken);

        var buffer = new byte[64 * 1024];
        while (true)
        {
            var read = await content.ReadAsync(buffer, cancellationToken);
            if (read == 0) break;
            var length = new byte[4];
            BinaryPrimitives.WriteInt32BigEndian(length, read);
            await network.WriteAsync(length, cancellationToken);
            await network.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
        }

        await network.WriteAsync(new byte[4], cancellationToken);
        await network.FlushAsync(cancellationToken);

        using var response = new MemoryStream();
        var one = new byte[1];
        while (response.Length < 4096)
        {
            var read = await network.ReadAsync(one, cancellationToken);
            if (read == 0) break;
            if (one[0] == (byte)'\n') break;
            response.WriteByte(one[0]);
        }

        var result = Encoding.UTF8.GetString(response.ToArray()).Trim();
        if (result.EndsWith(" OK", StringComparison.Ordinal))
            return new FileScanResult(true);
        if (result.Contains(" FOUND", StringComparison.Ordinal))
            return new FileScanResult(false, result);

        throw new InvalidOperationException($"ClamAV returned an invalid scan response: {result}");
    }
}
