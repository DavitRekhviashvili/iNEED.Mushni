namespace iNEED.Mushni.ApplicationService.Memories;

public interface IMemoryService
{
    Task<int> GetMemoryLoadAsync();
}
