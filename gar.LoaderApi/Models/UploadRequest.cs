namespace gar.LoaderApi.Models;

public record UploadRequest
{
    public required byte[] Content {get;set;}
    public required string FileName {get;set;}
}