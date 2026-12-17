namespace Permaviat;
public partial class MainWindow {
 Task<Change> SaveDraft(int id,string reason,Change? draft)=>draft==null
  ?api.Send<Change>("applications",new{serviceId=id,reason})
  :api.Send<Change>($"applications/{draft.Id}",new{serviceId=id,reason,draft.Version},true);
}
