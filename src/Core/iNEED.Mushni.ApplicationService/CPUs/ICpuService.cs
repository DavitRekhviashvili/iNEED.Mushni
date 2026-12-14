namespace iNEED.Mushni.ApplicationService.CPUs;

public interface ICpuService
{
   public Task<int> GetCpuLoadAsync();
}