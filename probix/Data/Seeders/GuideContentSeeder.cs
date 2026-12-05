using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Seeds the guides pages from the JSON files in Data/Seeders/SeedFiles when their tables are empty (idempotent; never overwrites staff edits):
    ///   area-guides.json      the 17 area guides of the old site (exported with tools/legacy-import/export-area-guides.mjs, HTML already reduced to article markup)
    ///   property-guides.json  the Property Guide (how to buy / sell / rent), written for Property Index
    /// plus the loan banks (names and logos of the old site's financial partners; interest rates are left empty until staff or the rates feed provide real ones).
    public class GuideContentSeeder
    {
        private readonly AppDbContext _db;
        public GuideContentSeeder(AppDbContext db) => _db = db;

        private static string? FilePath(string name)
        {
            foreach (var dir in new[] { Path.Combine(AppContext.BaseDirectory, "Data", "Seeders", "SeedFiles"), Path.Combine(Directory.GetCurrentDirectory(), "Data", "Seeders", "SeedFiles") })
            {
                var p = Path.Combine(dir, name);
                if (File.Exists(p)) return p;
            }
            return null;
        }

        private static string S(JsonElement e, string name) => e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() ?? "" : "";

        /// "SCHOOL LIST" -> "School list"; text that already has lower-case letters is left as it is.
        private static string Sentence(string s)
        {
            s = s.Trim();
            if (s.Length == 0 || s.Any(char.IsLower)) return s;
            var lower = s.ToLower(CultureInfo.InvariantCulture);
            return char.ToUpper(lower[0], CultureInfo.InvariantCulture) + lower[1..];
        }

        public async Task SeedAsync()
        {
            var by = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            await SeedAreaGuidesAsync(by);
            await SeedPropertyGuidesAsync(by);
            await SeedLoanBanksAsync(by);
            await SeedLoanFaqsAsync(by);
        }

        private async Task SeedAreaGuidesAsync(int by)
        {
            if (await _db.AreaGuideLists.AnyAsync()) return;
            var path = FilePath("area-guides.json");
            if (path == null) return;
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            var areas = await _db.Areas.AsNoTracking().Select(a => new { a.Id, a.Name }).ToListAsync();

            foreach (var a in doc.RootElement.EnumerateArray())
            {
                var title = S(a, "title_en");
                var match = areas.FirstOrDefault(x => x.Name.Equals(title, StringComparison.OrdinalIgnoreCase)) ?? areas.FirstOrDefault(x => title.StartsWith(x.Name, StringComparison.OrdinalIgnoreCase) || x.Name.StartsWith(title, StringComparison.OrdinalIgnoreCase));
                var list = new AreaGuideList
                {
                    CreatedBy = by, TitleEn = title, TitleBn = S(a, "title_bn"), Slug = S(a, "slug"),
                    Thumbnail = S(a, "thumbnail") is { Length: > 0 } t ? t : null, Banner = S(a, "banner") is { Length: > 0 } b ? b : null,
                    MetaDescription = S(a, "meta_description") is { Length: > 0 } m ? m : null,
                    ListingAreaId = match?.Id, SerialNo = a.TryGetProperty("serial", out var sn) ? sn.GetInt32() : 1, Status = true,
                };
                _db.AreaGuideLists.Add(list);
                await _db.SaveChangesAsync();

                foreach (var sec in a.GetProperty("sections").EnumerateArray())
                {
                    var option = new AreaGuideOption { CreatedBy = by, AreaListId = list.Id, TitleEn = Sentence(S(sec, "title_en")), TitleBn = S(sec, "title_bn"), Slug = S(sec, "slug"), Status = true };
                    _db.AreaGuideOptions.Add(option);
                    await _db.SaveChangesAsync();
                    _db.AreaGuideDetails.Add(new AreaGuideDetail
                    {
                        CreatedBy = by, AreaId = list.Id, OptionId = option.Id,
                        DescriptionEn = S(sec, "html_en") is { Length: > 0 } en ? en : null, DescriptionBn = S(sec, "html_bn") is { Length: > 0 } bn ? bn : null,
                        Image = S(sec, "image") is { Length: > 0 } img ? img : null, FirstVideoUrl = S(sec, "video") is { Length: > 0 } v ? v : null, Status = true,
                    });
                }
                await _db.SaveChangesAsync();
            }
        }

        private async Task SeedPropertyGuidesAsync(int by)
        {
            if (await _db.GuideLists.AnyAsync()) return;
            var path = FilePath("property-guides.json");
            if (path == null) return;
            using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(path));
            foreach (var g in doc.RootElement.EnumerateArray())
            {
                var list = new GuideList { CreatedBy = by, TitleEn = S(g, "title_en"), TitleBn = S(g, "title_bn"), Slug = S(g, "slug"), IntroEn = S(g, "intro_en"), IntroBn = S(g, "intro_bn"), Status = true };
                _db.GuideLists.Add(list);
                await _db.SaveChangesAsync();
                var n = 1;
                foreach (var step in g.GetProperty("steps").EnumerateArray())
                {
                    _db.GuideDetails.Add(new GuideDetail { CreatedBy = by, GuideId = list.Id, TitleEn = S(step, "t_en"), TitleBn = S(step, "t_bn"), Slug = $"step-{n++}", DescriptionEn = S(step, "en"), DescriptionBn = S(step, "bn"), Status = true });
                }
                await _db.SaveChangesAsync();
            }
        }

        private async Task SeedLoanBanksAsync(int by)
        {
            if (await _db.LoanBanks.AnyAsync()) return;
            const string files = "https://propertyindexbd.com/property-index-back-end/public/uploads/";
            var banks = new (string name, string logo)[]
            {
                ("City Bank", "6767f9d87d9d7.jpg"), ("DBH Finance Corporation Ltd", "6767fa80f3ef7.jpg"), ("IFIC Bank Ltd", "6767fdae1a801.jpg"),
                ("BRAC Bank", "67692f84e7aba.jpg"), ("EBL", "676803acf0530.jpg"), ("IDLC", "676800204febc.jpg"), ("MTB", "676930065352c.jpg"),
            };
            var serial = 1;
            foreach (var (name, logo) in banks) _db.LoanBanks.Add(new LoanBank { CreatedBy = by, BankName = name, Logo = files + logo, SerialNo = serial++, Status = true });
            await _db.SaveChangesAsync();
        }

        /// The home-loan questions of the old loan calculator page, shown on the Loan calculator and Home loan pages (Website management > FAQ).
        private async Task SeedLoanFaqsAsync(int by)
        {
            if (await _db.Faqs.AnyAsync(f => f.Pages != null && f.Pages.Contains("loan"))) return;
            _db.Faqs.AddRange(new[]
            {
            new Faq { CreatedBy = by, QuestionEn = "What is a home loan?", QuestionBn = "হোম লোন কী?", AnswerEn = "A home loan is the credit provided by a bank so that an individual can buy a property. It can only be used to get a home. The loan is repaid each month until the principal is cleared in full along with the interest.", AnswerBn = "হোম লোন হলো ব্যাংকের দেওয়া ঋণ, যা দিয়ে কোনো ব্যক্তি প্রপার্টি কিনতে পারেন। এটি শুধু বাড়ি কেনার কাজে ব্যবহার করা যায়। আসল ও সুদসহ পুরো টাকা শোধ না হওয়া পর্যন্ত প্রতি মাসে কিস্তি দিতে হয়।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 1, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "What are the different types of home loans?", QuestionBn = "হোম লোনের ধরন কী কী?", AnswerEn = "Usually only fixed-interest loans are available, with monthly repayments on a reducing balance basis. Interest is calculated on a monthly reducing balance rather than an annual one. As the market develops, adjustable-rate loans may become possible.", AnswerBn = "সাধারণত শুধু নির্দিষ্ট সুদের লোন পাওয়া যায়, যেখানে মাসিক কিস্তি কমতি স্থিতির ভিত্তিতে হয়। সুদ বার্ষিক নয়, মাসিক কমতি স্থিতির ওপর গণনা করা হয়। বাজার বিকশিত হলে পরিবর্তনশীল হারের লোনও আসতে পারে।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 2, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "How do I apply for a home loan?", QuestionBn = "কীভাবে হোম লোনের আবেদন করব?", AnswerEn = "Contact your bank or its customer care line and ask for the home loan department. The bank approves applications at its own discretion, and a qualified mortgage advisor can help you complete the application. Property Index can also guide you through it.", AnswerBn = "আপনার ব্যাংক বা কাস্টমার কেয়ারে যোগাযোগ করে হোম লোন বিভাগ চান। আবেদন অনুমোদন ব্যাংকের নিজস্ব সিদ্ধান্ত, আর একজন যোগ্য মর্টগেজ অ্যাডভাইজার আবেদন পূরণে সাহায্য করতে পারেন। প্রপার্টি ইনডেক্সও আপনাকে এই প্রক্রিয়ায় গাইড করতে পারে।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 3, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "What documents are required for a home loan application?", QuestionBn = "হোম লোনের আবেদনে কী কী কাগজ লাগে?", AnswerEn = "You will need the original property title deed in your own name, property insurance covering fire, earthquake, flood and cyclone, and the Irrevocable General Power of Attorney (IGPA). Your bank will confirm the full list.", AnswerBn = "আপনার নামে মূল দলিল, অগ্নি, ভূমিকম্প, বন্যা ও ঘূর্ণিঝড় কভার করা প্রপার্টি ইন্স্যুরেন্স এবং অপরিবর্তনীয় সাধারণ পাওয়ার অব অ্যাটর্নি (IGPA) লাগবে। পূর্ণ তালিকা আপনার ব্যাংক নিশ্চিত করবে।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 4, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "Can we make a joint application?", QuestionBn = "যৌথভাবে আবেদন করা যায় কি?", AnswerEn = "Yes. Joint applications are possible; married couples show the marriage certificate to the bank as evidence.", AnswerBn = "হ্যাঁ, যৌথ আবেদন সম্ভব; বিবাহিত দম্পতিরা প্রমাণ হিসেবে ব্যাংকে বিবাহ সনদ দেখান।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 5, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "How much can I borrow?", QuestionBn = "কত লোন পাব?", AnswerEn = "Usually no more than 70% of the property valuation can be borrowed, and this includes the registration cost.", AnswerBn = "সাধারণত প্রপার্টির মূল্যায়নের ৭০%-এর বেশি লোন পাওয়া যায় না, এর মধ্যে রেজিস্ট্রেশন খরচও ধরা হয়।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 6, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "What is home loan EMI and how is it calculated?", QuestionBn = "হোম লোনের EMI কী এবং কীভাবে হিসাব হয়?", AnswerEn = "EMI (equated monthly instalment) is the amount you repay each month until the loan is cleared. Enter the loan amount, the period and the interest rate in our calculator to see how much you will repay each month.", AnswerBn = "EMI (সমান মাসিক কিস্তি) হলো লোন শোধ না হওয়া পর্যন্ত প্রতি মাসে আপনার পরিশোধ করা টাকা। আমাদের ক্যালকুলেটরে লোনের পরিমাণ, মেয়াদ ও সুদের হার দিলে প্রতি মাসে কত দিতে হবে দেখতে পাবেন।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 7, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "Where can I get a home loan?", QuestionBn = "কোথা থেকে হোম লোন পাব?", AnswerEn = "Home loans are available from large local and international banks and financial institutions, such as HSBC, DBH, BRAC, IFIC, DBBL and others. It is also worth checking whether you qualify for a loan from the Bangladesh House Building Finance Corporation.", AnswerBn = "বড় দেশি ও আন্তর্জাতিক ব্যাংক ও আর্থিক প্রতিষ্ঠান, যেমন HSBC, DBH, BRAC, IFIC, DBBL ও অন্যান্য থেকে হোম লোন পাওয়া যায়। বাংলাদেশ হাউস বিল্ডিং ফাইন্যান্স কর্পোরেশন থেকে লোন পেতে পারেন কি না তাও দেখে নেওয়া ভালো।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 8, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "What is the repayment procedure?", QuestionBn = "পরিশোধের নিয়ম কী?", AnswerEn = "Repayments are monthly instalments. You choose the tenure, usually between 5 and 25 years, and the amount is typically debited automatically from your account.", AnswerBn = "পরিশোধ মাসিক কিস্তিতে। আপনি মেয়াদ বেছে নেন, সাধারণত ৫ থেকে ২৫ বছর, এবং টাকা সাধারণত আপনার অ্যাকাউন্ট থেকে স্বয়ংক্রিয়ভাবে কাটা হয়।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 9, Status = true },
            new Faq { CreatedBy = by, QuestionEn = "Can I repay my loan before the maturity date?", QuestionBn = "মেয়াদ শেষের আগে লোন শোধ করা যায় কি?", AnswerEn = "In most cases the bank offers a partial or early settlement facility, so you can pay off the loan as quickly as you wish. Ask your bank about any early-settlement fee.", AnswerBn = "বেশিরভাগ ক্ষেত্রে ব্যাংক আংশিক বা আগাম নিষ্পত্তির সুবিধা দেয়, তাই চাইলে দ্রুত লোন শোধ করতে পারেন। আগাম নিষ্পত্তির কোনো ফি আছে কি না ব্যাংকের কাছে জেনে নিন।", FaqType = "general", Pages = "loan,home-loan", SerialNo = 10, Status = true },
            });
            await _db.SaveChangesAsync();
        }
    }
}
