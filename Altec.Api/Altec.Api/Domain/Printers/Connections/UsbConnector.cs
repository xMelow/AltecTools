using System.Text;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Altec.Api.Domain.Printers.Communication;
using System.ComponentModel;
using Altec.Api.Exceptions;

namespace Altec.Api.Domain.Printers.Connections;

public class UsbConnector : IDisposable, IPrinterConnection
{

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    private static extern SafeFileHandle CreateFile(
        string lpFileName,
        uint dwDesiredAccess,
        uint dwShareMode,
        IntPtr lpSecurityAttributes,
        uint dwCreationDisposition,
        uint dwFlagsAndAttributes,
        IntPtr hTemplateFile
    );

    private const uint GENERIC_READ = 0x80000000;
    private const uint GENERIC_WRITE = 0x40000000;
    private const uint FILE_SHARE_READ = 0x01;
    private const uint FILE_SHARE_WRITE = 0x02;
    private const uint OPEN_EXISTING = 3;
    private const uint FILE_FLAG_OVERLAPPED = 0x40000000;
    private readonly SafeFileHandle _handle;
    private readonly FileStream _stream;
    private readonly string _devicePath;
    private static readonly TimeSpan TimeoutForOperation = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan TimeoutForNextByte = TimeSpan.FromSeconds(1);

    public UsbConnector(string devicePath)
    {
        _devicePath = devicePath;

        _handle = CreateFile(
            devicePath,
            GENERIC_READ | GENERIC_WRITE,
            FILE_SHARE_READ | FILE_SHARE_WRITE,
            IntPtr.Zero,
            OPEN_EXISTING,
            FILE_FLAG_OVERLAPPED,
            IntPtr.Zero);

        if (_handle.IsInvalid)
        {
            var windowsError = new Win32Exception(Marshal.GetLastWin32Error());
            throw new UpstreamPrinterUnreachableException(devicePath, windowsError);
        }

        _stream = new FileStream(_handle, FileAccess.ReadWrite, bufferSize: 4096, isAsync: true);
    }

    public async Task<string> Read(string? terminator = null)
    {
        using var cts = new CancellationTokenSource(TimeoutForOperation);
        try
        {
            var sb = new StringBuilder();

            while (terminator == null || !sb.ToString().EndsWith(terminator))
            {
                var buffer = new byte[4096];
                var readTask = _stream.ReadAsync(buffer, cts.Token).AsTask();
                var timeoutTask = Task.Delay(TimeoutForNextByte, cts.Token);
                var completed = await Task.WhenAny(readTask, timeoutTask);

                if (completed == readTask)
                {
                    var bytesRead = await readTask;
                    var result = Encoding.ASCII.GetString(buffer, 0, bytesRead);
                    sb.Append(result);
                }
                else
                {
                    if (terminator != null)
                        throw new UpstreamPrinterTimeoutException(_devicePath, new TimeoutException($"Timeout trying to read next printer byte after {TimeoutForNextByte.TotalSeconds} sec"));

                return sb.ToString();
                }
            }
            return sb.ToString();
        }
        catch(OperationCanceledException) when (cts.IsCancellationRequested)
        {
            throw new UpstreamPrinterTimeoutException(_devicePath, new TimeoutException($"Timeout trying to read printer data after {TimeoutForOperation.TotalSeconds} sec"));
        }
    }

    public async Task Send(string command) 
    {
        using var cts = new CancellationTokenSource(TimeoutForOperation);

        try
        {
            var data = Encoding.ASCII.GetBytes(command + "\r\n");
            await _stream.WriteAsync(data, cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            throw new UpstreamPrinterTimeoutException(_devicePath, new TimeoutException($"Timeout trying to send printer command after {TimeoutForOperation.TotalSeconds} sec"));
        }
        catch (IOException ex)
        {
            throw new UpstreamPrinterUnreachableException(_devicePath, ex);
        }
    }

    public async Task SendFiles(IEnumerable<PrinterFile> files)
    {
        using var cts = new CancellationTokenSource(TimeoutForOperation);

        try
        {
            foreach (var file in files)
            {
                var memPrefix = file.Memory switch 
                    { 
                        PrinterMemory.Flash => "F,", 
                        PrinterMemory.Dram => "D,", 
                        PrinterMemory.Card => "C,", 
                        _ => "" 
                    };
                var extension = Path.GetExtension(file.FileName).ToUpperInvariant();

                if (extension == ".BAS")
                {
                    var header = Encoding.ASCII.GetBytes($"DOWNLOAD {memPrefix}\"{file.FileName}\"\r\n");
                    await _stream.WriteAsync(header, cts.Token);
                    await file.Stream.CopyToAsync(_stream, cts.Token);
                    await _stream.WriteAsync(Encoding.ASCII.GetBytes("\r\nEOP\r\n"), cts.Token);
                }
                else
                {
                    using var ms = new MemoryStream();
                    await file.Stream.CopyToAsync(ms, cts.Token);
                    var fileBytes = ms.ToArray();
                    var header = Encoding.ASCII.GetBytes($"DOWNLOAD {memPrefix}\"{file.FileName}\",{fileBytes.Length},");
                    await _stream.WriteAsync(header, cts.Token);
                    await _stream.WriteAsync(fileBytes, cts.Token);
                    await _stream.WriteAsync(Encoding.ASCII.GetBytes("\r\n"), cts.Token);
                }
            }

            await _stream.FlushAsync(cts.Token);
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            throw new UpstreamPrinterTimeoutException(_devicePath, new TimeoutException($"Timeout trying to send printer files after {TimeoutForOperation.TotalSeconds} sec"));
        }
        catch (IOException ex)
        {
            throw new UpstreamPrinterUnreachableException(_devicePath, ex);
        }
    }
    
    public void Dispose()
    {
        _stream.Dispose();
        _handle.Dispose();
    }
}
