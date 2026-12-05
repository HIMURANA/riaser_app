using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Recruitment;

namespace ProBix.Data.Seeders
{
    /// Opt-in sample recruitment data for the read-only demo (set Demo:SeedRecruitment = true).
    /// Everything is tagged with the "JC-DEMO-" circular code so it is easy to find and remove, the insert is skipped when
    /// it already exists, and interview times are re-anchored to "now" on every start so the dashboard widget is never empty.
    public class DemoRecruitmentSeeder
    {
        private const string Prefix = "JC-DEMO-";
        private readonly AppDbContext _db;
        private readonly IConfiguration _config;

        public DemoRecruitmentSeeder(AppDbContext db, IConfiguration config)
        {
            _db = db;
            _config = config;
        }

        private static long Ms(DateTimeOffset d) => d.ToUnixTimeMilliseconds();

        /// Interview slots (hours from now) for the scheduled steps, in creation order.
        private static readonly double[] SlotHours = { -26, 2, 5, 27, 51, 75, 123 };

        public async Task SeedAsync()
        {
            if (!_config.GetValue<bool>("Demo:SeedRecruitment")) return;

            if (!await _db.JobCirculars.AnyAsync(j => j.Code.StartsWith(Prefix)))
                await InsertAsync();

            await ReanchorInterviewsAsync();
        }

        private async Task InsertAsync()
        {
            var now = DateTimeOffset.UtcNow;
            var dept = await _db.Departments.AsNoTracking().Select(d => (int?)d.Id).FirstOrDefaultAsync();
            var branch = await _db.Branches.AsNoTracking().Select(b => (int?)b.Id).FirstOrDefaultAsync();

            JobCircular Circ(string no, string title, string loc, EEmploymentType type, int vac, decimal min, decimal max, string skills, string desc, EJobCircularStatus st, int deadlineDays) => new()
            {
                Code = $"{Prefix}{no}",
                Title = title,
                Slug = $"demo-{no}-{title.ToLower().Replace(' ', '-')}",
                DepartmentId = dept,
                BranchId = branch,
                Location = loc,
                EmploymentType = type,
                Vacancy = vac,
                ExperienceMin = 1,
                ExperienceMax = 5,
                SalaryMin = min,
                SalaryMax = max,
                IsSalaryNegotiable = true,
                Education = "Bachelor degree in a relevant field",
                Skills = skills,
                Description = desc,
                Responsibilities = "Own day-to-day tasks, collaborate with the team and report progress weekly.",
                Requirements = "Good communication, a positive attitude and the skills listed above.",
                Benefits = "Festival bonus, health insurance, friendly team.",
                Deadline = Ms(now.AddDays(deadlineDays)),
                Status = st,
                PublishedAt = st == EJobCircularStatus.Draft ? null : Ms(now.AddDays(-12))
            };

            var sales = Circ("001", "Senior Sales Executive", "Dhaka", EEmploymentType.FullTime, 3, 35000, 55000, "Sales, CRM, Negotiation", "Close property deals and grow our client base.", EJobCircularStatus.Published, 14);
            var dev = Circ("002", "Frontend Developer", "Remote", EEmploymentType.Remote, 2, 50000, 80000, "Angular, TypeScript, Tailwind", "Build clean, fast web interfaces for our products.", EJobCircularStatus.Published, 21);
            var hr = Circ("003", "HR Intern", "Dhaka", EEmploymentType.Internship, 1, 10000, 15000, "Communication, MS Office", "Support the HR team with hiring and records.", EJobCircularStatus.Closed, -3);
            var acct = Circ("004", "Accounts Officer", "Chattogram", EEmploymentType.FullTime, 1, 30000, 45000, "Accounting, Excel, VAT", "Maintain books and prepare monthly reports.", EJobCircularStatus.Draft, 30);
            _db.JobCirculars.AddRange(sales, dev, hr, acct);
            await _db.SaveChangesAsync();

            HiringStep Step(JobCircular c, string name, EHiringStepType t, int order, decimal? pass = null, string? cond = null) =>
                new() { JobCircularId = c.Id, Name = name, StepType = t, SortOrder = order, PassMark = pass, ConditionNote = cond };

            var salesSteps = new[] { Step(sales, "Written test", EHiringStepType.Test, 1, 60, "Score 60+ to continue"), Step(sales, "HR interview", EHiringStepType.Interview, 2), Step(sales, "Final interview", EHiringStepType.Final, 3) };
            var devSteps = new[] { Step(dev, "Coding test", EHiringStepType.Test, 1, 70, "Score 70+ to continue"), Step(dev, "Technical interview", EHiringStepType.Interview, 2), Step(dev, "Final interview", EHiringStepType.Final, 3) };
            var hrStep = Step(hr, "HR interview", EHiringStepType.Interview, 1);
            _db.HiringSteps.AddRange(salesSteps);
            _db.HiringSteps.AddRange(devSteps);
            _db.HiringSteps.Add(hrStep);
            await _db.SaveChangesAsync();

            Candidate Cand(JobCircular c, string name, string phone, ECandidateSource src, ECandidateStatus st, string company, string pos, decimal yrs, decimal cur, decimal exp, string skills, int appliedDaysAgo) => new()
            {
                JobCircularId = c.Id,
                Name = name,
                Email = $"{name.ToLower().Replace(' ', '.')}@example.com",
                Phone = phone,
                PhoneKey = phone[^10..],
                Source = src,
                Status = st,
                AiStatus = src == ECandidateSource.Manual ? EAiParseStatus.NotRun : EAiParseStatus.Parsed,
                CurrentCompany = company,
                CurrentPosition = pos,
                ExperienceYears = yrs,
                CurrentSalary = cur,
                ExpectedSalary = exp,
                Education = "BBA, University of Dhaka",
                Skills = skills,
                Address = "Dhaka, Bangladesh",
                Summary = $"{yrs} years of experience as {pos}. Strong track record and keen to grow.",
                CoverLetter = "I am excited to apply for this role and believe my experience is a good fit.",
                SourceMessageId = src == ECandidateSource.Email ? $"demo-msg-{name.Replace(' ', '-')}" : null,
                CreatedAt = Ms(now.AddDays(-appliedDaysAgo)),
                UpdatedAt = Ms(now.AddDays(-appliedDaysAgo))
            };

            var cands = new List<Candidate>
            {
                Cand(sales, "Rahim Uddin", "01711000001", ECandidateSource.Website, ECandidateStatus.InProcess, "BuildWell Ltd", "Sales Executive", 3, 38000, 50000, "Sales, CRM", 9),
                Cand(sales, "Nadia Sultana", "01711000002", ECandidateSource.Email, ECandidateStatus.InProcess, "Homeland Realty", "Sales Officer", 4, 42000, 55000, "Negotiation, Sales", 8),
                Cand(sales, "Imran Hossain", "01711000003", ECandidateSource.Email, ECandidateStatus.Applied, "Skyline Group", "Marketing Executive", 2, 30000, 40000, "Marketing, Sales", 2),
                Cand(sales, "Tania Akter", "01711000004", ECandidateSource.Website, ECandidateStatus.Rejected, "-", "Fresh graduate", 0.5m, 0, 25000, "Communication", 10),
                Cand(sales, "Sabbir Ahmed", "01711000005", ECandidateSource.Manual, ECandidateStatus.Offered, "Metro Properties", "Senior Sales Executive", 5, 48000, 55000, "Sales, CRM, Leadership", 11),
                Cand(dev, "Farhan Karim", "01711000006", ECandidateSource.Website, ECandidateStatus.InProcess, "PixelCraft", "Frontend Developer", 3, 65000, 80000, "Angular, TypeScript", 7),
                Cand(dev, "Mitu Rahman", "01711000007", ECandidateSource.Email, ECandidateStatus.InProcess, "CodeNest", "UI Developer", 2, 55000, 70000, "Angular, Tailwind", 6),
                Cand(dev, "Arif Chowdhury", "01711000008", ECandidateSource.Email, ECandidateStatus.Applied, "Freelance", "Web Developer", 4, 60000, 75000, "React, Angular", 1),
                Cand(dev, "Lamia Islam", "01711000009", ECandidateSource.Website, ECandidateStatus.Joined, "NextGen IT", "Frontend Developer", 3, 62000, 72000, "Angular, RxJS", 20),
                Cand(hr, "Shuvo Das", "01711000010", ECandidateSource.Manual, ECandidateStatus.InProcess, "-", "Student", 0, 0, 12000, "MS Office", 15)
            };
            _db.Candidates.AddRange(cands);
            await _db.SaveChangesAsync();

            Candidate C(string n) => cands.First(x => x.Name == n);
            long? Slot(int i) => Ms(now.AddHours(SlotHours[i]));

            // Scheduled steps are created in the order SlotHours expects (see ReanchorInterviewsAsync).
            _db.CandidateSteps.AddRange(
                new CandidateStep { CandidateId = C("Rahim Uddin").Id, HiringStepId = salesSteps[0].Id, Status = ECandidateStepStatus.Passed, Score = 78, Remark = "Strong written test.", DecidedAt = Ms(now.AddDays(-6)) },
                new CandidateStep { CandidateId = C("Rahim Uddin").Id, HiringStepId = salesSteps[1].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(0), Venue = "Head Office, Level 4", Interviewer = "HR Manager" },
                new CandidateStep { CandidateId = C("Nadia Sultana").Id, HiringStepId = salesSteps[0].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(1), Venue = "Head Office, Level 4", Interviewer = "Sales Head" },
                new CandidateStep { CandidateId = C("Farhan Karim").Id, HiringStepId = devSteps[0].Id, Status = ECandidateStepStatus.Passed, Score = 85, DecidedAt = Ms(now.AddDays(-3)) },
                new CandidateStep { CandidateId = C("Farhan Karim").Id, HiringStepId = devSteps[1].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(2), Venue = "https://meet.google.com/demo-abc-xyz", Interviewer = "Tech Lead" },
                new CandidateStep { CandidateId = C("Mitu Rahman").Id, HiringStepId = devSteps[0].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(3), Venue = "Online test portal", Interviewer = "Tech Lead" },
                new CandidateStep { CandidateId = C("Sabbir Ahmed").Id, HiringStepId = salesSteps[0].Id, Status = ECandidateStepStatus.Passed, Score = 88, DecidedAt = Ms(now.AddDays(-8)) },
                new CandidateStep { CandidateId = C("Sabbir Ahmed").Id, HiringStepId = salesSteps[1].Id, Status = ECandidateStepStatus.Passed, Score = 80, DecidedAt = Ms(now.AddDays(-6)) },
                new CandidateStep { CandidateId = C("Sabbir Ahmed").Id, HiringStepId = salesSteps[2].Id, Status = ECandidateStepStatus.Passed, Score = 90, DecidedAt = Ms(now.AddDays(-4)) },
                new CandidateStep { CandidateId = C("Tania Akter").Id, HiringStepId = salesSteps[0].Id, Status = ECandidateStepStatus.Failed, Score = 41, Remark = "Below pass mark.", DecidedAt = Ms(now.AddDays(-7)) },
                new CandidateStep { CandidateId = C("Lamia Islam").Id, HiringStepId = devSteps[2].Id, Status = ECandidateStepStatus.Passed, Score = 92, DecidedAt = Ms(now.AddDays(-14)) },
                new CandidateStep { CandidateId = C("Arif Chowdhury").Id, HiringStepId = devSteps[0].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(4), Venue = "Online test portal", Interviewer = "Tech Lead" },
                new CandidateStep { CandidateId = C("Imran Hossain").Id, HiringStepId = salesSteps[0].Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(5), Venue = "Head Office, Level 4", Interviewer = "HR Manager" },
                new CandidateStep { CandidateId = C("Shuvo Das").Id, HiringStepId = hrStep.Id, Status = ECandidateStepStatus.Scheduled, ScheduledAt = Slot(6), Venue = "Head Office, Level 2", Interviewer = "HR Manager" });

            _db.CandidateMessages.AddRange(
                new CandidateMessage { CandidateId = C("Rahim Uddin").Id, Channel = EMessageChannel.Email, Status = EMessageStatus.Sent, ToAddress = C("Rahim Uddin").Email, Subject = "Interview invitation", Body = "You are invited to the HR interview. Please confirm your availability." },
                new CandidateMessage { CandidateId = C("Rahim Uddin").Id, Channel = EMessageChannel.WhatsApp, Status = EMessageStatus.Sent, ToAddress = C("Rahim Uddin").Phone, Subject = "hr_interview_invitation", Body = "Interview invitation sent." },
                new CandidateMessage { CandidateId = C("Nadia Sultana").Id, Channel = EMessageChannel.Call, Status = EMessageStatus.Logged, ToAddress = C("Nadia Sultana").Phone, Subject = "Phone call", Body = "Confirmed she can attend the test." },
                new CandidateMessage { CandidateId = C("Tania Akter").Id, Channel = EMessageChannel.Email, Status = EMessageStatus.Sent, ToAddress = C("Tania Akter").Email, Subject = "Application update", Body = "Thank you for applying. We will not move forward at this time." });

            _db.CandidateLetters.AddRange(
                new CandidateLetter { CandidateId = C("Sabbir Ahmed").Id, Type = ELetterType.Offer, ReferenceNo = "OFR-DEMO-0001", Designation = "Senior Sales Executive", Department = "Sales", Salary = 52000, JoiningDate = Ms(now.AddDays(20)), ValidUntil = Ms(now.AddDays(7)), Body = "We are pleased to offer you the position of Senior Sales Executive.", SignatoryName = "A. Rahman", SignatoryTitle = "HR Manager", Status = ELetterStatus.Sent, SentAt = Ms(now.AddDays(-2)) },
                new CandidateLetter { CandidateId = C("Lamia Islam").Id, Type = ELetterType.Offer, ReferenceNo = "OFR-DEMO-0002", Designation = "Frontend Developer", Department = "Technology", Salary = 70000, JoiningDate = Ms(now.AddDays(-5)), ValidUntil = Ms(now.AddDays(-12)), Body = "We are pleased to offer you the position of Frontend Developer.", SignatoryName = "A. Rahman", SignatoryTitle = "HR Manager", Status = ELetterStatus.Accepted, SentAt = Ms(now.AddDays(-16)), RespondedAt = Ms(now.AddDays(-14)) },
                new CandidateLetter { CandidateId = C("Lamia Islam").Id, Type = ELetterType.Appointment, ReferenceNo = "APT-DEMO-0001", Designation = "Frontend Developer", Department = "Technology", Salary = 70000, JoiningDate = Ms(now.AddDays(-5)), Body = "This letter confirms your appointment as Frontend Developer.", SignatoryName = "A. Rahman", SignatoryTitle = "HR Manager", Status = ELetterStatus.Sent, SentAt = Ms(now.AddDays(-8)) },
                new CandidateLetter { CandidateId = C("Rahim Uddin").Id, Type = ELetterType.Offer, ReferenceNo = "OFR-DEMO-0003", Designation = "Sales Executive", Department = "Sales", Salary = 45000, Body = "Draft offer, not yet sent.", SignatoryName = "A. Rahman", SignatoryTitle = "HR Manager", Status = ELetterStatus.Draft });

            // Email Applications page: recent imports plus one failure so every state is visible.
            foreach (var n in new[] { "Nadia Sultana", "Imran Hossain", "Mitu Rahman", "Arif Chowdhury" })
            {
                var c = C(n);
                var code = c.JobCircularId == sales.Id ? sales.Code : dev.Code;
                _db.EmailIntakeLogs.Add(new EmailIntakeLog { MessageId = $"demo-msg-{n.Replace(' ', '-')}", FromEmail = c.Email, Subject = $"Application for {code}", Outcome = EEmailIntakeOutcome.Imported, Detail = "Imported with AI CV reading.", CandidateId = c.Id });
            }
            _db.EmailIntakeLogs.Add(new EmailIntakeLog { MessageId = "demo-msg-failed-1", FromEmail = "applicant@example.com", Subject = $"Application {sales.Code}", Outcome = EEmailIntakeOutcome.Failed, Detail = "CV attachment could not be read." });
            await _db.SaveChangesAsync();
        }

        private async Task ReanchorInterviewsAsync()
        {
            var now = DateTimeOffset.UtcNow;
            var scheduled = await _db.CandidateSteps
                .Where(s => s.Status == ECandidateStepStatus.Scheduled && s.Candidate!.JobCircular!.Code.StartsWith(Prefix))
                .OrderBy(s => s.Id).ToListAsync();
            for (var i = 0; i < scheduled.Count && i < SlotHours.Length; i++)
                scheduled[i].ScheduledAt = Ms(now.AddHours(SlotHours[i]));
            if (scheduled.Count > 0) await _db.SaveChangesAsync();
        }
    }
}
