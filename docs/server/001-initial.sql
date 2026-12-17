CREATE TABLE "Audit" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Audit" PRIMARY KEY AUTOINCREMENT,
    "UserId" INTEGER NOT NULL,
    "Action" TEXT NOT NULL,
    "Trace" TEXT NOT NULL,
    "RequestId" INTEGER NOT NULL,
    "Created" TEXT NOT NULL
);


CREATE TABLE "Services" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Services" PRIMARY KEY AUTOINCREMENT,
    "Title" TEXT NOT NULL,
    "Requirement" TEXT NOT NULL
);


CREATE TABLE "StudyGroup" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_StudyGroup" PRIMARY KEY AUTOINCREMENT,
    "Code" TEXT NOT NULL
);


CREATE TABLE "Users" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Users" PRIMARY KEY AUTOINCREMENT,
    "Login" TEXT NOT NULL,
    "Hash" TEXT NOT NULL,
    "Name" TEXT NOT NULL,
    "Role" TEXT NOT NULL,
    "ApplicantId" TEXT NULL,
    "GroupId" INTEGER NULL,
    "IsStudent" INTEGER NULL,
    "CheckedAt" TEXT NULL,
    "LastAttempt" TEXT NULL,
    CONSTRAINT "FK_Users_StudyGroup_GroupId" FOREIGN KEY ("GroupId") REFERENCES "StudyGroup" ("Id")
);


CREATE TABLE "Lessons" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Lessons" PRIMARY KEY AUTOINCREMENT,
    "GroupId" INTEGER NOT NULL,
    "TeacherId" INTEGER NOT NULL,
    "Subject" TEXT NOT NULL,
    "Semester" INTEGER NOT NULL,
    CONSTRAINT "FK_Lessons_StudyGroup_GroupId" FOREIGN KEY ("GroupId") REFERENCES "StudyGroup" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Lessons_Users_TeacherId" FOREIGN KEY ("TeacherId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Requests" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Requests" PRIMARY KEY AUTOINCREMENT,
    "StudentId" INTEGER NOT NULL,
    "ServiceId" INTEGER NOT NULL,
    "Reason" TEXT NOT NULL,
    "State" TEXT NOT NULL,
    "Message" TEXT NOT NULL,
    "Check" TEXT NOT NULL,
    "Version" INTEGER NOT NULL,
    "Created" TEXT NOT NULL,
    CONSTRAINT "FK_Requests_Services_ServiceId" FOREIGN KEY ("ServiceId") REFERENCES "Services" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Requests_Users_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Grades" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Grades" PRIMARY KEY AUTOINCREMENT,
    "LessonId" INTEGER NOT NULL,
    "StudentId" INTEGER NOT NULL,
    "Mark" INTEGER NOT NULL,
    CONSTRAINT "FK_Grades_Lessons_LessonId" FOREIGN KEY ("LessonId") REFERENCES "Lessons" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Grades_Users_StudentId" FOREIGN KEY ("StudentId") REFERENCES "Users" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Awards" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Awards" PRIMARY KEY AUTOINCREMENT,
    "RequestId" INTEGER NOT NULL,
    "Amount" TEXT NOT NULL,
    "Start" TEXT NOT NULL,
    "End" TEXT NOT NULL,
    CONSTRAINT "FK_Awards_Requests_RequestId" FOREIGN KEY ("RequestId") REFERENCES "Requests" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Files" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Files" PRIMARY KEY AUTOINCREMENT,
    "RequestId" INTEGER NOT NULL,
    "Version" INTEGER NOT NULL,
    "Mime" TEXT NOT NULL,
    "StorageKey" TEXT NOT NULL,
    "Digest" TEXT NOT NULL,
    CONSTRAINT "FK_Files_Requests_RequestId" FOREIGN KEY ("RequestId") REFERENCES "Requests" ("Id") ON DELETE CASCADE
);


CREATE TABLE "History" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_History" PRIMARY KEY AUTOINCREMENT,
    "RequestId" INTEGER NOT NULL,
    "Version" INTEGER NOT NULL,
    "State" TEXT NOT NULL,
    "Message" TEXT NOT NULL,
    "Check" TEXT NOT NULL,
    "Created" TEXT NOT NULL,
    CONSTRAINT "FK_History_Requests_RequestId" FOREIGN KEY ("RequestId") REFERENCES "Requests" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Notices" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Notices" PRIMARY KEY AUTOINCREMENT,
    "StudentId" INTEGER NOT NULL,
    "RequestId" INTEGER NOT NULL,
    "Text" TEXT NOT NULL,
    "Created" TEXT NOT NULL,
    "Read" INTEGER NOT NULL,
    CONSTRAINT "FK_Notices_Requests_RequestId" FOREIGN KEY ("RequestId") REFERENCES "Requests" ("Id") ON DELETE CASCADE
);


CREATE TABLE "Payments" (
    "Id" INTEGER NOT NULL CONSTRAINT "PK_Payments" PRIMARY KEY AUTOINCREMENT,
    "AwardId" INTEGER NOT NULL,
    "Period" TEXT NOT NULL,
    "Paid" INTEGER NOT NULL,
    "PaidAt" TEXT NULL,
    CONSTRAINT "FK_Payments_Awards_AwardId" FOREIGN KEY ("AwardId") REFERENCES "Awards" ("Id") ON DELETE CASCADE
);


CREATE UNIQUE INDEX "IX_Awards_RequestId" ON "Awards" ("RequestId");


CREATE UNIQUE INDEX "IX_Files_RequestId_Version" ON "Files" ("RequestId", "Version");


CREATE INDEX "IX_Grades_LessonId" ON "Grades" ("LessonId");


CREATE UNIQUE INDEX "IX_Grades_StudentId_LessonId" ON "Grades" ("StudentId", "LessonId");


CREATE INDEX "IX_History_RequestId" ON "History" ("RequestId");


CREATE INDEX "IX_Lessons_GroupId" ON "Lessons" ("GroupId");


CREATE INDEX "IX_Lessons_TeacherId" ON "Lessons" ("TeacherId");


CREATE INDEX "IX_Notices_RequestId" ON "Notices" ("RequestId");


CREATE UNIQUE INDEX "IX_Payments_AwardId_Period" ON "Payments" ("AwardId", "Period");


CREATE INDEX "IX_Requests_ServiceId" ON "Requests" ("ServiceId");


CREATE INDEX "IX_Requests_StudentId" ON "Requests" ("StudentId");


CREATE UNIQUE INDEX "IX_Users_ApplicantId" ON "Users" ("ApplicantId");


CREATE INDEX "IX_Users_GroupId" ON "Users" ("GroupId");


CREATE UNIQUE INDEX "IX_Users_Login" ON "Users" ("Login");


