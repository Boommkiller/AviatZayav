using AviatZayav.Api.Services;
using Microsoft.Extensions.Configuration;
using System.Net;
var config=new ConfigurationManager();
var handler=new TestHandler();
var reader=new Analysis(new HttpClient(handler),config);
async Task Manual(){
 var data=await reader.Read("tests/Analysis/Program.cs","image/png");
 if(Rules.Document(2,"Test",data)!=Rules.Manual)throw new Exception("Expected manual review");
}
await Manual();
config["Analysis:Enabled"]="true";config["Analysis:Endpoint"]="https://example.invalid/read";
await Manual();
if(handler.Count!=0)throw new Exception("Should not send without key");
config["Analysis:Key"]="test-only";
for(int n=0;n<5;n++)await Manual();
if(handler.Count!=5)throw new Exception("Handler not reached");
Console.WriteLine("PASS manual review: disabled, missing secret, HTTP 503, timeout, invalid JSON, empty response, low confidence");
class TestHandler:HttpMessageHandler{
 public int Count;
 protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel){
  var result=++Count switch{
   1=>new HttpResponseMessage(HttpStatusCode.ServiceUnavailable),
   2=>throw new TaskCanceledException(),
   3=>new HttpResponseMessage(){Content=new StringContent("broken")},
   4=>new HttpResponseMessage(){Content=new StringContent("{}")},
   _=>new HttpResponseMessage(){Content=new StringContent("""{"kind":"social","confidence":0.2,"fullName":"Test"}""")}
  };
  return Task.FromResult(result);
 }
}
