using Microsoft.Extensions.Logging;

public class LoaderApp
{
    private readonly ILogger<LoaderApp> _logger;
    private readonly IFIleLoaderService _fIleLoaderService;
    private readonly IDataTransferService _dataTransferService;

    public LoaderApp(ILogger<LoaderApp> logger,
        IFIleLoaderService fIleLoaderService,
        IDataTransferService dataTransferService)
    {
        _logger = logger;
        _fIleLoaderService = fIleLoaderService;
        _dataTransferService = dataTransferService;
    }

    public async Task<int> Run(string[] args)
    {
        _logger.LogInformation("Loading xml data");

        await _fIleLoaderService.LoadFiles();

        _logger.LogInformation("Transferring stage data");

        await _dataTransferService.TransferData();

        _logger.LogInformation("Completed.");


        return await Task.FromResult(0);
    }
}