public partial class Portal{
 void LogAction(int id,int actor,string action)=>db.Audit.Add(new Audit{RequestId=id,UserId=actor,Action=action,Trace=HttpContext.TraceIdentifier});
}
