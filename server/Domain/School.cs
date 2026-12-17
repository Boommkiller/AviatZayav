namespace AviatZayav.Domain;

public class StudyGroup {public int Id {get;set;} public required string Code {get;set;}}
public class Lesson {
 public int Id {get;set;}
 public int GroupId {get;set;}
 public StudyGroup Group {get;set;}=null!;
 public int TeacherId {get;set;}
 public User Teacher {get;set;}=null!;
 public required string Subject {get;set;}
 public int Semester {get;set;}
}
public class Grade {
 public int Id {get;set;}
 public int LessonId {get;set;}
 public Lesson Lesson {get;set;}=null!;
 public int StudentId {get;set;}
 public User Student {get;set;}=null!;
 public int Mark {get;set;}
}
