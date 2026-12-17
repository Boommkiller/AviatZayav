using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Threading.RateLimiting;
public record LoginForm(string Login,string Password);
public class Sessions {
 readonly ConcurrentDictionary<string,(int Id,DateTime Until)> active=new();
 public string Issue(int id){
  foreach(var item in active)if(item.Value.Until<=DateTime.UtcNow)active.TryRemove(item.Key,out _);
  var key=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
  active[key]=(id,DateTime.UtcNow.AddHours(2)); return key;
 }
 public int Read(string key)=>active.TryGetValue(key,out var s)&&s.Until>DateTime.UtcNow?s.Id:0;
 public void End(string key)=>active.TryRemove(key,out _);
}
public class Fault(int status,string message):Exception(message){public int Status=>status;}
[ApiController,Route("api/v1")]
public partial class Portal(Database db,Sessions sessions,Registry registry,Analysis analysis,IConfiguration cfg):ControllerBase {
 string Token=>Request.Headers.Authorization.ToString() is string s && s.StartsWith("Bearer ")?s[7..]:"";
 User Me(params string[] roles){
  var user=db.Users.Find(sessions.Read(Token))??throw new Fault(401,"Войдите в систему заново.");
  if(roles.Length>0&&!roles.Contains(user.Role))throw new Fault(403,"Недостаточно прав.");
  return user;
 }
 [HttpPost("auth/login"),Microsoft.AspNetCore.RateLimiting.EnableRateLimiting("login")]
 public object Login(LoginForm input){
  var user=db.Users.SingleOrDefault(x=>x.Login==input.Login);
  if(user==null||new PasswordHasher<User>().VerifyHashedPassword(user,user.Hash,input.Password)==PasswordVerificationResult.Failed)
   throw new Fault(401,"Проверьте логин и пароль.");
  return new{token=sessions.Issue(user.Id),user};
 }
 [HttpPost("auth/logout")] public object Logout(){sessions.End(Token);return new{ok=true};}
}
