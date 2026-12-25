public class DataTransferService : IDataTransferService
{
    public async Task TransferData()
    {
        await Task.Yield();
    }
}