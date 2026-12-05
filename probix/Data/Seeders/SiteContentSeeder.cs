using Microsoft.EntityFrameworkCore;
using ProBix.Entity.Website;

namespace ProBix.Data.Seeders
{
    /// Default content for the public website pages, so a fresh database shows a complete page that staff can then edit in
    /// Website management. Idempotent: it only adds rows that are missing (a section by page+section key, a block by page+section+serial)
    /// and never overwrites or re-enables anything staff changed or deleted-then-disabled.
    public class SiteContentSeeder
    {
        private readonly AppDbContext _db;
        public SiteContentSeeder(AppDbContext db) => _db = db;

        private static (string en, string bn) T(string en, string bn) => (en, bn);

        public async Task SeedAsync()
        {
            var creator = await _db.Users.AsNoTracking().Where(u => u.IsSuper == true).Select(u => u.Id).FirstOrDefaultAsync();
            await SeedHomeSectionsAsync(creator);
            await SeedSharedSectionsAsync(creator);
            await SeedHomeBlocksAsync(creator);
            await SeedAreaHighlightsAsync(creator);
            await SeedPartnersAsync(creator);
            await SeedProjectsAsync(creator);
        }

        private async Task Section(int by, string page, string key, int serial, (string en, string bn) eyebrow, (string en, string bn) title, (string en, string bn) subtitle, (string en, string bn)? cta = null, string? ctaUrl = null)
        {
            if (await _db.SiteSections.AnyAsync(x => x.PageKey == page && x.SectionKey == key)) return;
            _db.SiteSections.Add(new SiteSection
            {
                PageKey = page, SectionKey = key, SerialNo = serial, Enabled = true, CreatedBy = by,
                EyebrowEn = eyebrow.en, EyebrowBn = eyebrow.bn, TitleEn = title.en, TitleBn = title.bn, SubtitleEn = subtitle.en, SubtitleBn = subtitle.bn,
                CtaLabelEn = cta?.en, CtaLabelBn = cta?.bn, CtaUrl = ctaUrl,
            });
        }

        private async Task Block(int by, string page, string section, int serial, (string en, string bn) title, (string en, string bn)? body = null, string? icon = null, string? value = null, (string en, string bn)? cta = null, string? link = null, (string en, string bn)? subtitle = null)
        {
            if (await _db.SiteBlocks.AnyAsync(x => x.PageKey == page && x.SectionKey == section && x.SerialNo == serial)) return;
            _db.SiteBlocks.Add(new SiteBlock
            {
                PageKey = page, SectionKey = section, SerialNo = serial, Status = true, CreatedBy = by, Icon = icon, Value = value, LinkUrl = link,
                TitleEn = title.en, TitleBn = title.bn, BodyEn = body?.en, BodyBn = body?.bn, SubtitleEn = subtitle?.en, SubtitleBn = subtitle?.bn,
                CtaEn = cta?.en, CtaBn = cta?.bn,
            });
        }

        private async Task SeedHomeSectionsAsync(int by)
        {
            const string p = "home";
            await Section(by, p, "ai", 20, T("AI property assistant", "এআই প্রপার্টি সহকারী"), T("Just tell us what you need. Our AI finds it.", "আপনার চাহিদা বলুন, বাকিটা এআই খুঁজে দেবে।"),
                T("Describe your dream home in English or বাংলা and get matching verified properties in seconds.", "আপনার স্বপ্নের বাড়ি বাংলা বা English-এ বর্ণনা করুন, কয়েক সেকেন্ডেই মানানসই যাচাই করা প্রপার্টি পান।"));
            await Section(by, p, "areas", 10, T("Properties by area", "এলাকাভিত্তিক প্রপার্টি"), T("Find your home in the area you love", "পছন্দের এলাকায় আপনার ঠিকানা খুঁজুন"),
                T("Bashundhara and Uttara are our home ground. Browse verified flats there, or explore other areas of Dhaka.", "বসুন্ধরা ও উত্তরা আমাদের নিজস্ব এলাকা। সেখানকার যাচাই করা ফ্ল্যাট দেখুন, অথবা ঢাকার অন্য এলাকাও ঘুরে দেখুন।"),
                T("See all areas", "সব এলাকা দেখুন"), "/area-guides");
            await Section(by, p, "exclusive", 30, T("Our exclusive properties", "আমাদের এক্সক্লুসিভ প্রপার্টি"), T("Hand-picked homes you should not miss", "বাছাই করা বাড়ি, যা মিস করা উচিত নয়"),
                T("Hot deals, urgent sales and our newest listings, all checked by our team.", "হট ডিল, জরুরি বিক্রি আর একদম নতুন লিস্টিং, সবই আমাদের টিমের যাচাই করা।"),
                T("Explore more properties", "আরও প্রপার্টি দেখুন"), "/properties");
            await Section(by, p, "help", 40, T("How Property Index helps", "প্রপার্টি ইনডেক্স যেভাবে পাশে থাকে"), T("From first visit to your own keys, we handle the hard parts", "প্রথম ভিজিট থেকে নিজের চাবি হাতে পাওয়া পর্যন্ত, কঠিন কাজগুলো আমরা সামলাই"),
                T("Buying a flat or land, or renting a home, should not mean chasing papers. Our team checks everything, so you only have to choose.", "ফ্ল্যাট বা জমি কেনা কিংবা বাসা ভাড়া নেওয়া মানে কাগজপত্রের পেছনে ছোটা নয়। আমাদের টিম সবকিছু যাচাই করে, আপনি শুধু পছন্দ করুন।"));
            await Section(by, p, "stats", 50, T("Success stories", "সাফল্যের গল্প"), T("Numbers that show the trust people place in us", "সংখ্যায় আমাদের প্রতি মানুষের আস্থা"),
                T("Years of honest work in Bashundhara, Uttara and across Dhaka.", "বসুন্ধরা, উত্তরা ও ঢাকা জুড়ে বছরের পর বছর সততার সাথে কাজ।"));
            await Section(by, p, "testimonials", 60, T("Testimonials", "গ্রাহকদের কথা"), T("What our customers say", "আমাদের গ্রাহকরা কী বলছেন"),
                T("Real words from people who bought, rented or sold with Property Index.", "যারা প্রপার্টি ইনডেক্সের মাধ্যমে কিনেছেন, ভাড়া নিয়েছেন বা বিক্রি করেছেন তাঁদের নিজের কথা।"));
            await Section(by, p, "partners", 70, T("Reliable partners", "বিশ্বস্ত পার্টনার"), T("Trusted by leading banks and partners", "শীর্ষ ব্যাংক ও পার্টনারদের আস্থাভাজন"),
                T("We work with these financial partners to make your home loan simple.", "আপনার হোম লোন সহজ করতে আমরা এই আর্থিক পার্টনারদের সাথে কাজ করি।"));
            await Section(by, p, "faq", 80, T("FAQ", "জিজ্ঞাসা"), T("Frequently asked questions", "সাধারণ জিজ্ঞাসা"),
                T("Quick answers about buying, renting and selling with Property Index.", "প্রপার্টি ইনডেক্সের মাধ্যমে কেনা, ভাড়া নেওয়া ও বিক্রি নিয়ে দ্রুত উত্তর।"));
            await Section(by, p, "explore", 90, T("Explore more", "আরও দেখুন"), T("Explore more properties", "আরও প্রপার্টি দেখুন"),
                T("Popular searches, by area, size and type, that always lead to real listings.", "এলাকা, সাইজ ও ধরন অনুযায়ী জনপ্রিয় সার্চ, যা সবসময় আসল লিস্টিংয়ে নিয়ে যায়।"));
            await _db.SaveChangesAsync();
        }

        private async Task SeedSharedSectionsAsync(int by)
        {
            const string p = "site-closing";
            await Section(by, p, "advisor_cta", 1, T("Talk to a Property Index advisor", "প্রপার্টি ইনডেক্স অ্যাডভাইজারের সাথে কথা বলুন"), T("Need help choosing the right property?", "সঠিক প্রপার্টি বেছে নিতে সাহায্য দরকার?"), T("Call or WhatsApp us and our team will guide you.", "কল বা হোয়াটসঅ্যাপে যোগাযোগ করুন, আমাদের টিম আপনাকে গাইড করবে।"));
            await _db.SaveChangesAsync();
        }

        private async Task SeedHomeBlocksAsync(int by)
        {
            const string p = "home";

            // Who are you? (tabs: what do you want to do)
            await Block(by, p, "help_audience", 1, T("Buy a flat", "ফ্ল্যাট কিনুন"),
                T("See verified ready and under-construction flats in Bashundhara, Uttara and across Dhaka. We check the documents and the price for you before you pay anything.", "বসুন্ধরা, উত্তরা ও ঢাকা জুড়ে যাচাই করা রেডি ও নির্মাণাধীন ফ্ল্যাট দেখুন। টাকা দেওয়ার আগেই আমরা কাগজপত্র ও দাম যাচাই করে দিই।"),
                "building-2", "buy", T("Find flats", "ফ্ল্যাট খুঁজুন"), "/properties?purpose=buy", T("Ready, near-handover and under-construction", "রেডি, হ্যান্ডওভারের কাছাকাছি ও নির্মাণাধীন"));
            await Block(by, p, "help_audience", 2, T("Buy land", "জমি কিনুন"),
                T("Plots by block and katha with clear ownership checks. Our own legal team vets the papers, so you buy with peace of mind.", "ব্লক ও কাঠা অনুযায়ী প্লট, মালিকানা যাচাইসহ। আমাদের নিজস্ব আইনি টিম কাগজপত্র দেখে, তাই আপনি নিশ্চিন্তে কিনতে পারেন।"),
                "land-plot", "land", T("Find land", "জমি খুঁজুন"), "/properties?purpose=land", T("Plots by block and katha", "ব্লক ও কাঠা অনুযায়ী প্লট"));
            await Block(by, p, "help_audience", 3, T("Rent a home", "বাসা ভাড়া নিন"),
                T("Apartments and commercial space for rent, matched to your budget and area. We arrange the visits and take care of the paperwork.", "আপনার বাজেট ও এলাকা অনুযায়ী ভাড়ার অ্যাপার্টমেন্ট ও কমার্শিয়াল স্পেস। ভিজিট ও কাগজপত্রের কাজ আমরা দেখি।"),
                "key-round", "rent", T("Find rentals", "ভাড়া খুঁজুন"), "/properties?purpose=rent", T("Apartments and commercial space", "অ্যাপার্টমেন্ট ও কমার্শিয়াল স্পেস"));
            await Block(by, p, "help_audience", 4, T("Sell or rent out", "বিক্রি বা ভাড়া দিন"),
                T("List your property with Property Index and reach serious buyers and tenants. Share what you know and an advisor does the rest.", "আপনার প্রপার্টি প্রপার্টি ইনডেক্সে তালিকাভুক্ত করুন এবং আগ্রহী ক্রেতা ও ভাড়াটিয়াদের কাছে পৌঁছান। আপনি যা জানেন বলুন, বাকিটা অ্যাডভাইজার করবেন।"),
                "handshake", "sell", T("Add your property", "প্রপার্টি যোগ করুন"), "/add-property", T("We find the right buyer or tenant", "সঠিক ক্রেতা বা ভাড়াটিয়া খুঁজে দিই"));

            // Why it is easy
            await Block(by, p, "help_pillars", 1, T("Free for buyers and renters", "ক্রেতা ও ভাড়াটিয়ার জন্য বিনামূল্যে"),
                T("No fee to find, visit and choose a property with us.", "আমাদের সাথে প্রপার্টি খোঁজা, দেখা ও পছন্দ করায় কোনো ফি নেই।"), "badge-percent");
            await Block(by, p, "help_pillars", 2, T("Authentic, verified properties", "আসল ও যাচাই করা প্রপার্টি"),
                T("Every listing is checked by our team before it goes live.", "প্রতিটি লিস্টিং প্রকাশের আগে আমাদের টিম যাচাই করে।"), "shield-check");
            await Block(by, p, "help_pillars", 3, T("In-house legal team", "নিজস্ব আইনি টিম"),
                T("Our own legal advisors vet ownership papers and deeds for you.", "আমাদের নিজস্ব আইন উপদেষ্টারা আপনার জন্য মালিকানার কাগজ ও দলিল যাচাই করেন।"), "scale");
            await Block(by, p, "help_pillars", 4, T("Price you can trust", "বিশ্বাসযোগ্য দাম"),
                T("We verify the market price, so you never overpay.", "আমরা বাজারদর যাচাই করি, যাতে আপনাকে বেশি দিতে না হয়।"), "calculator");
            await Block(by, p, "help_pillars", 5, T("Easy payment options", "সহজ পেমেন্ট সুবিধা"),
                T("Bank loan help, instalment plans, and a small token to get started.", "ব্যাংক লোনে সহায়তা, কিস্তির সুবিধা, আর শুরু করতে সামান্য টোকেন মানি।"), "wallet");

            // The easy process
            await Block(by, p, "help_steps", 1, T("Contact us", "যোগাযোগ করুন"),
                T("Call, WhatsApp or send a request. Tell us your budget and the area you like.", "কল, হোয়াটসঅ্যাপ করুন বা অনুরোধ পাঠান। আপনার বাজেট ও পছন্দের এলাকা জানান।"), "phone-call");
            await Block(by, p, "help_steps", 2, T("Visit many properties", "অনেক প্রপার্টি ঘুরে দেখুন"),
                T("We arrange visits to several verified options so you can compare in person.", "একাধিক যাচাই করা প্রপার্টি ভিজিটের ব্যবস্থা করি, যাতে নিজের চোখে তুলনা করতে পারেন।"), "map-pin");
            await Block(by, p, "help_steps", 3, T("Choose your favourite", "পছন্দেরটি বেছে নিন"),
                T("Take your time. There is no pressure and no cost for choosing.", "সময় নিন। কোনো চাপ নেই, বেছে নিতে কোনো খরচও নেই।"), "heart");
            await Block(by, p, "help_steps", 4, T("We verify documents and price", "আমরা কাগজ ও দাম যাচাই করি"),
                T("Our legal team checks the documents and we verify the price. All the follow-up work is our responsibility.", "আমাদের আইনি টিম কাগজপত্র দেখে এবং আমরা দাম যাচাই করি। পরবর্তী সব কাজের দায়িত্ব আমাদের।"), "file-check");
            await Block(by, p, "help_steps", 5, T("Pay a token and become the owner", "টোকেন মানি দিয়ে মালিক হোন"),
                T("Start with just a token money. We also help with a bank loan or an instalment plan for the rest.", "শুধু টোকেন মানি দিয়ে শুরু করুন। বাকি অংশের জন্য ব্যাংক লোন বা কিস্তির ব্যবস্থায়ও আমরা সাহায্য করি।"), "key-round");

            // Payment solutions
            await Block(by, p, "help_payment", 1, T("Bank loan support", "ব্যাংক লোনে সহায়তা"),
                T("We help you pick a bank and prepare the application for a faster home loan.", "ব্যাংক বেছে নিতে ও আবেদন প্রস্তুত করতে সাহায্য করি, যাতে হোম লোন দ্রুত পান।"), "landmark", null, T("See how", "জানুন"), "/home-loan");
            await Block(by, p, "help_payment", 2, T("Instalment plans", "কিস্তির সুবিধা"),
                T("Spread the payment over comfortable instalments where the owner or developer offers it.", "মালিক বা ডেভেলপার সুযোগ দিলে আরামদায়ক কিস্তিতে পেমেন্ট ভাগ করে নিন।"), "calendar-clock");
            await Block(by, p, "help_payment", 3, T("Just a token to begin", "শুরু করতে শুধু টোকেন"),
                T("Reserve your property with a token money and complete the rest step by step.", "টোকেন মানি দিয়ে প্রপার্টি রিজার্ভ করুন এবং বাকি কাজ ধাপে ধাপে সম্পন্ন করুন।"), "hand-coins");

            // Success stories (values come from the old About Us admin data)
            await Block(by, p, "stats", 1, T("Property listed", "প্রপার্টি লিস্টেড"), null, "building-2", "20000+");
            await Block(by, p, "stats", 2, T("Experienced employees", "অভিজ্ঞ কর্মী"), null, "users", "70+");
            await Block(by, p, "stats", 3, T("Successful deals", "সফল ডিল"), null, "handshake", "2000+");
            await Block(by, p, "stats", 4, T("Customers in our database", "আমাদের ডাটাবেসে গ্রাহক"), null, "contact", "50000+");
            await _db.SaveChangesAsync();
        }

        private async Task SeedAreaHighlightsAsync(int by)
        {
            if (await _db.AreaHighlights.AnyAsync()) return;
            // (name in the master Area table or a close variant, Bangla, tagline, featured)
            var wanted = new (string name, string bn, string tagEn, string tagBn, bool featured)[]
            {
                ("Bashundhara", "বসুন্ধরা", "Modern living near Jamuna Future Park and Evercare Hospital", "যমুনা ফিউচার পার্ক ও এভারকেয়ার হাসপাতালের কাছে আধুনিক জীবন", true),
                ("Uttara", "উত্তরা", "Planned sectors with easy airport access", "পরিকল্পিত সেক্টর, বিমানবন্দরে সহজ যাতায়াত", true),
                ("Purbachal", "পূর্বাচল", "The new town of the future", "ভবিষ্যতের নতুন শহর", false),
                ("Gulshan", "গুলশান", "Dhaka's prime address", "ঢাকার অভিজাত ঠিকানা", false),
                ("Banani", "বনানী", "Central, lively and well connected", "কেন্দ্রীয়, প্রাণবন্ত ও সুসংযুক্ত", false),
                ("Niketon", "নিকেতন", "Quiet residential lanes close to Gulshan", "গুলশানের কাছে শান্ত আবাসিক এলাকা", false),
                ("Dhanmondi", "ধানমন্ডি", "Established, green and full of schools", "প্রতিষ্ঠিত, সবুজ ও স্কুলে ভরা", false),
                ("Nikunja", "নিকুঞ্জ", "Calm neighbourhood beside the airport road", "বিমানবন্দর সড়কের পাশে শান্ত পাড়া", false),
            };
            var areas = await _db.Areas.AsNoTracking().Select(a => new { a.Id, a.Name }).ToListAsync();
            var serial = 1;
            foreach (var w in wanted)
            {
                var match = areas.FirstOrDefault(a => a.Name.Equals(w.name, StringComparison.OrdinalIgnoreCase))
                    ?? areas.FirstOrDefault(a => a.Name.StartsWith(w.name, StringComparison.OrdinalIgnoreCase));
                _db.AreaHighlights.Add(new AreaHighlight
                {
                    AreaId = match?.Id ?? 0, NameEn = w.name, NameBn = w.bn, Slug = w.name.ToLowerInvariant(), TaglineEn = w.tagEn, TaglineBn = w.tagBn,
                    IsFeatured = w.featured, SerialNo = serial++, Status = true, CreatedBy = by,
                });
            }
            await _db.SaveChangesAsync();
        }

        /// The financial partners of the old website (logos stay on the old server as absolute URLs until staff upload new ones).
        private async Task SeedPartnersAsync(int by)
        {
            if (await _db.Partners.AnyAsync()) return;
            const string files = "https://propertyindexbd.com/property-index-back-end/public/uploads/";
            var partners = new (string name, string logo)[]
            {
                ("City Bank", "6767f9d87d9d7.jpg"), ("DBH Finance Corporation Ltd", "6767fa80f3ef7.jpg"), ("IFIC Bank Ltd", "6767fdae1a801.jpg"),
                ("BRAC Bank", "67692f84e7aba.jpg"), ("EBL", "676803acf0530.jpg"), ("IDLC", "676800204febc.jpg"), ("MTB", "676930065352c.jpg"),
            };
            var serial = 1;
            foreach (var (name, logo) in partners)
                _db.Partners.Add(new Partner { Name = name, Logo = files + logo, SerialNo = serial++, Status = true, CreatedBy = by });
            await _db.SaveChangesAsync();
        }

        /// The one real project of the old site (its landing page was hand-built, the old API has no projects). Staff add the rest in the admin.
        private async Task SeedProjectsAsync(int by)
        {
            if (await _db.Projects.AnyAsync()) return;
            const string img = "https://propertyindexbd.com/projects/shornalir-shorno/assets/images/thumbs/";
            string Json(object o) => System.Text.Json.JsonSerializer.Serialize(o);
            _db.Projects.Add(new Project
            {
                CreatedBy = by, Slug = "shornalir-shorno", TitleEn = "Shornali'r Shorno", TitleBn = "স্বর্ণালীর স্বর্ণ", ProjectStatus = Project.Ongoing, IsFeatured = true, SerialNo = 1, Status = true,
                TaglineEn = "An investment for future living", TaglineBn = "ভবিষ্যৎ জীবনের জন্য একটি বিনিয়োগ",
                SummaryEn = "Imagine owning a property in one of Dhaka's most rapidly growing areas. Our latest project features spacious apartments and unbeatable convenience. Ready to make your next move?",
                SummaryBn = "ঢাকার দ্রুত বেড়ে ওঠা এলাকাগুলোর একটিতে নিজের প্রপার্টির মালিক হওয়ার কথা ভাবুন। আমাদের নতুন প্রজেক্টে আছে প্রশস্ত অ্যাপার্টমেন্ট ও অতুলনীয় সুবিধা। পরবর্তী পদক্ষেপ নিতে প্রস্তুত?",
                LocationEn = "Bashundhara R/A, Dhaka", LocationBn = "বসুন্ধরা আবাসিক এলাকা, ঢাকা",
                AddressEn = "Rupayan Shopping Square, Lift-7, Block-G, Bashundhara R/A, Dhaka, Bangladesh (sales office)",
                HeroImage = img + "building.png", ThemeColor = "#0b4d2e",
                LandSize = "7.5 Katha (12.40 Decimal)", ApartmentSize = "1648 Sqft.", BuildingSize = "G+M+7 Storied", Bedrooms = 3, Bathrooms = 3, Balconies = 4, HasParking = true,
                ContactPhone = "01619-913922", ContactWhatsapp = "01321-216163",
                SpecsJson = Json(new[]
                {
                    new { label_en = "Land size", label_bn = "জমির পরিমাণ", value_en = "7.5 Katha (12.40 Decimal)", value_bn = "৭.৫ কাঠা (১২.৪০ শতক)", icon = "land-plot" },
                    new { label_en = "Apartment size", label_bn = "অ্যাপার্টমেন্টের আকার", value_en = "1648 Sqft.", value_bn = "১৬৪৮ বর্গফুট", icon = "maximize" },
                    new { label_en = "Building size", label_bn = "ভবনের আকার", value_en = "G+M+7 Storied", value_bn = "জি+এম+৭ তলা", icon = "building-2" },
                }),
                DistancesJson = Json(new[]
                {
                    new { place_en = "Kuril Biswa Road", place_bn = "কুড়িল বিশ্বরোড", time_en = "5 minutes drive", time_bn = "৫ মিনিটের ড্রাইভ" },
                    new { place_en = "Shahjalal International Airport", place_bn = "হযরত শাহজালাল আন্তর্জাতিক বিমানবন্দর", time_en = "12 minutes drive", time_bn = "১২ মিনিটের ড্রাইভ" },
                    new { place_en = "Purbachal New Town", place_bn = "পূর্বাচল নতুন শহর", time_en = "10 minutes drive", time_bn = "১০ মিনিটের ড্রাইভ" },
                    new { place_en = "Evercare Hospital, Bashundhara R/A", place_bn = "এভারকেয়ার হাসপাতাল, বসুন্ধরা আ/এ", time_en = "10 minutes drive", time_bn = "১০ মিনিটের ড্রাইভ" },
                }),
                FloorPlansJson = Json(new[] { new { label_en = "Floor (1st to 7th)", label_bn = "ফ্লোর (১ম থেকে ৭ম)", image = img + "floor-plan.png" } }),
                GalleryJson = Json(new[]
                {
                    new { image = img + "apartment.png", caption_en = "Apartment", caption_bn = "অ্যাপার্টমেন্ট" },
                    new { image = img + "bed.jpg", caption_en = "Bedroom", caption_bn = "বেডরুম" },
                    new { image = img + "mezzanine.jpg", caption_en = "Mezzanine", caption_bn = "মেজানাইন" },
                    new { image = img + "draw.jpg", caption_en = "Drawing room", caption_bn = "ড্রয়িং রুম" },
                    new { image = img + "bath.jpg", caption_en = "Bathroom", caption_bn = "বাথরুম" },
                    new { image = img + "kitchen.jpg", caption_en = "Kitchen", caption_bn = "কিচেন" },
                }),
            });
            await _db.SaveChangesAsync();
        }
    }
}
