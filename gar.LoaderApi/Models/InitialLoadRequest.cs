namespace gar.LoaderApi.Models;

public record InitialLoadRequest
{
    public required string ZipPath {get;set;}
    public required string[] Regions {get;set;}
}