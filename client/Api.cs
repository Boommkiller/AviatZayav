using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text.Json;
using System.IO;
namespace Permaviat;
public class Api {
 readonly HttpClient http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(25)};
 public Api(){
  var address=Environment.GetEnvironmentVariable("AVIAT_SERVER")??"http://127.0.0.1:5188";
  if(!Uri.TryCreate(address,UriKind.Absolute,out var root)||!(root.Scheme=="https"||root.IsLoopback&&root.Scheme=="http"))
   throw new InvalidOperationException("Для подключения требуется HTTPS или локальный адрес.");
  http.BaseAddress=new Uri(root,"/api/v1/");
 }
 public void Authorize(string? token)=>http.DefaultRequestHeaders.Authorization=token==null?null:new("Bearer",token);
 public async Task<T> Send<T>(string path,object? body=null,bool patch=false){
  using var request=new HttpRequestMessage(body==null?HttpMethod.Get:patch?HttpMethod.Patch:HttpMethod.Post,path);
  if(body!=null)request.Content=body as HttpContent??JsonContent.Create(body);
  using var response=await http.SendAsync(request);
  if(!response.IsSuccessStatusCode){
   string text=$"Сервер ответил {(int)response.StatusCode}. Повторите позже.";
   try{
    using var json=JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    if(json.RootElement.TryGetProperty("message",out var msg))text=msg.GetString()??text;
    if(json.RootElement.TryGetProperty("traceId",out var trace))text+="   •   "+trace.GetString();
   }catch(JsonException){}
   throw new HttpRequestException(text,null,response.StatusCode);
  }
  if(typeof(T)==typeof(byte[]))return (T)(object)await response.Content.ReadAsByteArrayAsync();
  return (await response.Content.ReadFromJsonAsync<T>())!;
 }
 public async Task<Change> Upload(Change draft,string file){
  if(new FileInfo(file).Length>5242880)throw new InvalidOperationException("Размер файла превышает 5 МБ.");
  using var form=new MultipartFormDataContent();
  form.Add(new ByteArrayContent(await File.ReadAllBytesAsync(file)),"file","document"+Path.GetExtension(file));
  return await Send<Change>($"applications/{draft.Id}/documents?version={draft.Version}",form);
 }
}
