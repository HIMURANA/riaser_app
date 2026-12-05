using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Default content for the Services pages (Interior, Home loan): the two interior services of the old site, the repeating
    /// "why / process" blocks and a few interior FAQs. Idempotent; staff edit everything afterwards in Website management.
    public class ServiceContentSeeder
    {
        private readonly AppDbContext _db;
        public ServiceContentSeeder(AppDbContext db) => _db = db;

        private static (string en, string bn) T(string en, string bn) => (en, bn);

        public async Task SeedAsync()
        {
            var by = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            await SeedInteriorsAsync(by);
            await SeedBlocksAsync(by);
            await SeedInteriorFaqsAsync(by);
            await SeedLandFaqsAsync(by);
            await _db.SaveChangesAsync();
        }

        private async Task SeedInteriorsAsync(int by)
        {
            if (await _db.Interiors.AnyAsync()) return;
            const string files = "https://propertyindexbd.com/property-index-back-end/public/uploads/";
            _db.Interiors.AddRange(
                new Interior
                {
                    CreatedBy = by, Slug = "commercial-interior-design", BannerImage = files + "673d7f5d8b460.jpg", Status = true,
                    TitleEn = "Commercial Interior Design", TitleBn = "বাণিজ্যিক অভ্যন্তর নকশা",
                    SubtitleEn = "Creating functional and stylish spaces for offices, retail, and commercial environments.",
                    SubtitleBn = "অফিস, খুচরা, এবং বাণিজ্যিক পরিবেশের জন্য কার্যকরী এবং আড়ম্বরপূর্ণ স্থান তৈরি করা।",
                },
                new Interior
                {
                    CreatedBy = by, Slug = "renovation-remodeling-services", BannerImage = files + "673d7f969caad.jpg", Status = true,
                    TitleEn = "Renovation & Remodeling Services", TitleBn = "সংস্কার এবং পুনর্নির্মাণ পরিষেবা",
                    SubtitleEn = "Comprehensive renovation services to transform and modernize your living or work space.",
                    SubtitleBn = "আপনার বাসস্থান বা কাজের স্থানকে রূপান্তর ও আধুনিকীকরণ করতে ব্যাপক সংস্কার পরিষেবা।",
                });
            await _db.SaveChangesAsync();
        }

        private async Task Block(int by, string page, string section, int serial, (string en, string bn) title, (string en, string bn)? body, string icon, (string en, string bn)? cta = null, string? link = null)
        {
            if (await _db.SiteBlocks.AnyAsync(x => x.PageKey == page && x.SectionKey == section && x.SerialNo == serial)) return;
            _db.SiteBlocks.Add(new SiteBlock
            {
                PageKey = page, SectionKey = section, SerialNo = serial, Status = true, CreatedBy = by, Icon = icon, LinkUrl = link,
                TitleEn = title.en, TitleBn = title.bn, BodyEn = body?.en, BodyBn = body?.bn, CtaEn = cta?.en, CtaBn = cta?.bn,
            });
        }

        private async Task SeedBlocksAsync(int by)
        {
            // Interior: why Property Index + how it works
            await Block(by, "interior", "interior_why", 1, T("Designed around your space", "আপনার স্থান অনুযায়ী নকশা"), T("We start from how you live or work, then design the layout, lighting and storage around it.", "আপনি কীভাবে থাকেন বা কাজ করেন তা দিয়ে শুরু করি, তারপর সেই অনুযায়ী লেআউট, আলো ও স্টোরেজ সাজাই।"), "ruler");
            await Block(by, "interior", "interior_why", 2, T("A clear scope and budget", "পরিষ্কার কাজের পরিধি ও বাজেট"), T("You see what is included and what it costs before the work begins.", "কাজ শুরুর আগেই দেখতে পান কী কী থাকছে এবং কত খরচ হবে।"), "wallet");
            await Block(by, "interior", "interior_why", 3, T("Quality materials and finishing", "মানসম্মত উপকরণ ও ফিনিশিং"), T("Durable materials and careful finishing, chosen with you.", "টেকসই উপকরণ ও যত্নের ফিনিশিং, আপনার সাথে আলোচনা করে বাছাই।"), "gem");
            await Block(by, "interior", "interior_why", 4, T("One team, start to finish", "শুরু থেকে শেষ পর্যন্ত একটি টিম"), T("From the first sketch to handover, one team keeps the project on track.", "প্রথম স্কেচ থেকে হস্তান্তর পর্যন্ত একটি টিম কাজ এগিয়ে নেয়।"), "users");

            await Block(by, "interior", "interior_process", 1, T("Tell us about your space", "আপনার স্থান সম্পর্কে জানান"), T("Send a short request with the type of space, size and location.", "স্থানের ধরন, আকার ও অবস্থান দিয়ে ছোট একটি অনুরোধ পাঠান।"), "send");
            await Block(by, "interior", "interior_process", 2, T("We call and understand your needs", "আমরা কল করে প্রয়োজন বুঝে নিই"), T("An advisor calls to talk about your needs, taste and budget.", "একজন অ্যাডভাইজার কল করে আপনার প্রয়োজন, রুচি ও বাজেট নিয়ে কথা বলেন।"), "phone-call");
            await Block(by, "interior", "interior_process", 3, T("Design and quotation", "নকশা ও কোটেশন"), T("You receive a design direction and a clear quotation to review.", "আপনি নকশার দিকনির্দেশনা ও পরিষ্কার কোটেশন পান, পর্যালোচনার জন্য।"), "pencil-ruler");
            await Block(by, "interior", "interior_process", 4, T("Work and handover", "কাজ ও হস্তান্তর"), T("Once you approve, the work begins and is handed over finished.", "আপনি অনুমোদন দিলে কাজ শুরু হয় এবং শেষ করে হস্তান্তর করা হয়।"), "key-round");

            // Home loan: how we help
            await Block(by, "home-loan", "loan_why", 1, T("We compare banks for you", "আমরা ব্যাংক তুলনা করি"), T("We explain the options of the banks we work with so you can choose with confidence.", "আমরা যেসব ব্যাংকের সাথে কাজ করি তাদের অপশন বুঝিয়ে দিই, যাতে আপনি আত্মবিশ্বাসের সাথে বেছে নিতে পারেন।"), "scale");
            await Block(by, "home-loan", "loan_why", 2, T("Paperwork, step by step", "কাগজপত্র, ধাপে ধাপে"), T("We tell you which documents the bank needs and help you prepare the application.", "ব্যাংকের কোন কোন কাগজ লাগবে জানাই এবং আবেদন প্রস্তুত করতে সাহায্য করি।"), "file-check");
            await Block(by, "home-loan", "loan_why", 3, T("One point of contact", "একজন যোগাযোগকারী"), T("An advisor stays with you from choosing a property to the loan decision.", "প্রপার্টি বাছাই থেকে লোনের সিদ্ধান্ত পর্যন্ত একজন অ্যাডভাইজার আপনার সাথে থাকেন।"), "headset");
            await Block(by, "home-loan", "loan_why", 4, T("Ready, under construction or land", "রেডি, নির্মাণাধীন বা জমি"), T("Tell us what you are buying and we will guide you on the right loan route.", "আপনি কী কিনছেন জানান, সঠিক লোনের পথ আমরা দেখিয়ে দেব।"), "building-2");
        }

        private async Task SeedInteriorFaqsAsync(int by)
        {
            if (await _db.Faqs.AnyAsync(f => f.Pages != null && f.Pages.Contains("interior"))) return;
            (string qe, string qb, string ae, string ab)[] rows =
            {
                ("What kinds of spaces do you design?", "কী ধরনের স্থানের নকশা করেন?", "We work on offices, shops and other commercial spaces, and on renovation and remodelling of homes and workplaces.", "আমরা অফিস, দোকান ও অন্যান্য বাণিজ্যিক স্থান এবং বাসা ও কর্মস্থলের সংস্কার ও পুনর্নির্মাণের কাজ করি।"),
                ("How do I start?", "কীভাবে শুরু করব?", "Send the short request on this page with the type of space, its size and location. An advisor will call you to understand your needs.", "এই পাতার ছোট ফর্মে স্থানের ধরন, আকার ও অবস্থান জানিয়ে অনুরোধ পাঠান। একজন অ্যাডভাইজার কল করে আপনার প্রয়োজন বুঝে নেবেন।"),
                ("Will I know the cost before the work starts?", "কাজ শুরুর আগে কি খরচ জানতে পারব?", "Yes. You receive a quotation to review before you decide to go ahead.", "হ্যাঁ। এগিয়ে যাওয়ার সিদ্ধান্তের আগে পর্যালোচনার জন্য একটি কোটেশন পাবেন।"),
                ("Can you work on a property I bought through Property Index?", "প্রপার্টি ইনডেক্স থেকে কেনা প্রপার্টিতে কি কাজ করবেন?", "Yes, and you can also ask for interior work on any other property. Mention it in your request.", "হ্যাঁ, অন্য যেকোনো প্রপার্টির জন্যও ইন্টেরিয়রের কাজ চাইতে পারেন। অনুরোধে তা উল্লেখ করুন।"),
            };
            var n = 1;
            foreach (var (qe, qb, ae, ab) in rows)
                _db.Faqs.Add(new Faq { CreatedBy = by, QuestionEn = qe, QuestionBn = qb, AnswerEn = ae, AnswerBn = ab, FaqType = "general", Pages = "interior", SerialNo = n++, Status = true });
        }

        private async Task SeedLandFaqsAsync(int by)
        {
            if (await _db.Faqs.AnyAsync(f => f.Pages != null && f.Pages.Contains("land"))) return;
            (string qe, string qb, string ae, string ab)[] rows =
            {
                ("How many square feet is one katha?", "এক কাঠায় কত বর্গফুট?", "In Dhaka and most places one katha is 720 square feet. The size can differ in some districts, so confirm it in the deed.", "ঢাকা ও বেশিরভাগ জায়গায় এক কাঠা ৭২০ বর্গফুট। কিছু জেলায় মাপ ভিন্ন হতে পারে, তাই দলিলে নিশ্চিত হয়ে নিন।"),
                ("How many katha make one bigha?", "কত কাঠায় এক বিঘা?", "One bigha is 20 katha, which is 14,400 square feet.", "এক বিঘা ২০ কাঠা, অর্থাৎ ১৪,৪০০ বর্গফুট।"),
                ("What is a decimal (shotok)?", "শতক কী?", "One decimal is 435.6 square feet. 100 decimals make one acre (43,560 square feet).", "এক শতক ৪৩৫.৬ বর্গফুট। ১০০ শতকে এক একর (৪৩,৫৬০ বর্গফুট)।"),
            };
            var n = 1;
            foreach (var (qe, qb, ae, ab) in rows)
                _db.Faqs.Add(new Faq { CreatedBy = by, QuestionEn = qe, QuestionBn = qb, AnswerEn = ae, AnswerBn = ab, FaqType = "general", Pages = "land", SerialNo = n++, Status = true });
        }
    }
}
