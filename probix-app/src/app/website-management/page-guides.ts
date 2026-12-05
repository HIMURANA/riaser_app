/**
 * The "How this works" panel shown at the top of every Website management screen: where the content appears on the public website and what
 * adding, editing and deleting does there. One entry per screen; the key is the route path (or the cms-crud config key).
 * Keep the wording plain: these are read by editors, not developers.
 */
export interface GuidePlace {
    label: string;
    /** path on the public website, e.g. /blog */
    path: string;
}

export interface PageGuide {
    /** one sentence: what this screen controls */
    summary: string;
    /** where the content shows on the website */
    appearsOn: GuidePlace[];
    add: string;
    edit: string;
    delete: string;
    tips?: string[];
}

const LIVE = 'Changes go live on the website within about a minute (no deployment).';

const home: GuidePlace = { label: 'Home page', path: '/' };

export const PAGE_GUIDES: Record<string, PageGuide> = {
    'home-hero': {
        summary: 'The big video or slideshow with the headline and the search box at the top of the Home page.',
        appearsOn: [home],
        add: 'The first time, Save creates the hero. Until then the website shows its built-in video and text.',
        edit: 'Saving replaces the video / images and the headline on the Home page. ' + LIVE,
        delete: 'There is no delete. To change it, upload new media and save. Keep the video short (under 3 MB) so the Home page stays fast.',
        tips: ['Title and sub-heading are needed in both English and Bangla.', 'One image gives a still hero, two or more give a slideshow.']
    },
    banners: {
        summary: 'The picture, slideshow, video and localized heading text behind the top of a page.',
        appearsOn: [],
        add: 'Add one image for a still banner, several for a slideshow, or upload a short MP4 video.',
        edit: 'Saving changes the top banner of that page. ' + LIVE,
        delete: 'Remove all images (or the video) and save to go back to the plain dark-gold banner. Nothing else on the page changes.',
        tips: ['Use wide pictures, at least 1600 px, and keep important things in the middle: the heading sits on the left.', 'A dark layer is added automatically so the heading stays readable.']
    },
    texts: {
        summary: 'Every sentence of the website pages (labels, headings, buttons, explanations) with the built-in text next to your version.',
        appearsOn: [],
        add: 'There is nothing to add: every text of the website is already listed. Type your version in English and/or Bangla and press Save.',
        edit: 'Saving replaces that sentence on the website in the chosen language. ' + LIVE + ' Keep {placeholders} (like {count}) exactly as they are.',
        delete: '"Back to built-in text" removes your version and the website shows the original sentence again.',
        tips: ['Page titles, search-engine texts and banner headings are in Page Texts.', 'A text left empty in one language uses the built-in text of that language.']
    },
    'page-texts': {
        summary: 'The search-engine title and description, share image and optional page introduction of every page.',
        appearsOn: [home, { label: 'Any page', path: '/' }],
        add: 'There is one row per page already. Add a row only for a page that has none. Each page can have one row.',
        edit: 'Saving changes the browser tab title, the Google result text, the share preview (Facebook / WhatsApp) and optional page introduction. Banner heading text is managed in Page Banners. ' + LIVE,
        delete: 'Deleting a row returns that page to its built-in titles and heading.',
        tips: ['Title about 55 characters, description about 150 characters: Google cuts longer ones.', 'Use Page Banners for the visible eyebrow, heading and sub-heading at the top of a page.']
    },
    'site-settings': {
        summary: 'Company details used everywhere: footer, advisor Call / WhatsApp buttons, address, phones, social links.',
        appearsOn: [{ label: 'Footer (every page)', path: '/' }, { label: 'Contact page', path: '/contact-us' }],
        add: 'There is a single settings record: you only edit it.',
        edit: 'Saving updates the footer and every Call / WhatsApp button on the site at once. ' + LIVE,
        delete: 'There is no delete. Empty fields fall back to the website\'s built-in values.',
        tips: ['Check the advisor phone carefully: it is the number visitors call from every property.']
    },
    navigation: {
        summary: 'The menus of the website: the header menu and the footer columns.',
        appearsOn: [{ label: 'Header and footer (every page)', path: '/' }],
        add: 'Add a menu item with its label (English and Bangla) and link. Use "Add under" to put it inside a dropdown.',
        edit: 'Saving changes the label, link or order in the menu. ' + LIVE,
        delete: 'Deleting an item also deletes everything under it. To hide it for a while, switch "Show on the website" off.',
        tips: ['An item with items under it becomes a dropdown; items two levels deep become the wide Properties-style panel.', 'Link to a page of the site, like /blog, or a full https:// address.']
    },
    'page-sections': {
        summary: 'Show, hide, reorder and re-word the sections of a page (small label, heading, sub-heading, button).',
        appearsOn: [home],
        add: 'Add a row only for a section the website already supports (the key hint under the field lists the Home sections). An unknown key does nothing.',
        edit: 'Saving changes the section heading texts and position. ' + LIVE,
        delete: 'Deleting a row puts the section back to its built-in text and position. To hide a section, switch "Show this section" off instead.',
        tips: ['Order: smaller numbers come first.']
    },
    'content-blocks': {
        summary: 'The cards, steps and counters inside the sections of a page (for example "How Property Index helps", the counters, the Add Property steps).',
        appearsOn: [home, { label: 'Add property', path: '/add-property' }, { label: 'Home loan', path: '/home-loan' }, { label: 'Interior', path: '/interior' }],
        add: 'A new block appears inside the section you choose (page + section key). Use an existing block as a model for the keys.',
        edit: 'Saving changes that card / step / counter. ' + LIVE,
        delete: 'Removes the card from its section. If a section has no blocks left it may disappear from the page.',
        tips: ['Icon names come from lucide.dev/icons, for example shield-check.']
    },
    testimonials: {
        summary: 'Customer reviews shown on the Home page.',
        appearsOn: [home],
        add: 'A new review appears on the Home page when Status is on. The section stays hidden while there are no reviews.',
        edit: 'Saving changes the review everywhere it shows. ' + LIVE,
        delete: 'Removes the review for good. To hide it, switch Status off.',
        tips: ['Only add real reviews with the customer\'s permission.']
    },
    partner: {
        summary: 'Logos of partner banks and companies ("Reliable partners").',
        appearsOn: [home],
        add: 'A new logo joins the partner strip on the Home page when Status is on.',
        edit: 'Saving changes the name, logo or link. ' + LIVE,
        delete: 'Removes the logo for good. To hide it, switch Status off.',
        tips: ['Use a logo on a transparent or white background (PNG).']
    },
    faq: {
        summary: 'Questions and answers shown in the FAQ sections of the website.',
        appearsOn: [home, { label: 'Properties list', path: '/properties' }, { label: 'Loan calculator', path: '/loan-calculator' }, { label: 'Home loan', path: '/home-loan' }, { label: 'Interior', path: '/interior' }, { label: 'Land calculator', path: '/land-area-calculator' }],
        add: 'A new FAQ appears on the pages ticked in "Show on pages" (a FAQ with no page ticked is saved but not shown).',
        edit: 'Saving changes the wording on every page that shows it. ' + LIVE,
        delete: 'Removes it from all pages for good. To hide it for a while, switch Status off.',
        tips: ['Order: smaller numbers come first.']
    },
    'area-highlights': {
        summary: 'The areas promoted in "Find your home in the area you love" on the Home page.',
        appearsOn: [home],
        add: 'A new area card appears on the Home page. Choose the area so its live property count and link work.',
        edit: 'Saving changes the name, tagline or picture. ' + LIVE,
        delete: 'Removes the area card from the Home page (the area itself and its properties are not touched).',
        tips: ['"Featured" areas get the big card with a property carousel.']
    },
    'onboarded-properties': {
        summary: 'Every property approved for onboarding, with what the website shows about it: PI code, title, description, shown or hidden, and Home-page tags.',
        appearsOn: [{ label: 'Properties list', path: '/properties' }, home],
        add: 'Properties are onboarded in Product Management (approve onboard). Here you only edit what the website shows: nothing is added.',
        edit: 'Saving updates the property page and the search. Showing a hidden property puts it on the website; hiding removes it from search and its page shows "not found". ' + LIVE,
        delete: 'There is no delete. Hide a property to take it off the website; it stays in the system.',
        tips: ['Changing the PI code changes the property web address: old links and bookmarks stop working.', 'A good description (area, who it suits, what is special) helps visitors call.', 'Tags (Hot, Urgent, Exclusive) put it in the Home page tabs while it is shown.']
    },
    'property-tags': {
        summary: 'Marks published properties as Hot, Urgent or Exclusive for the tabs on the Home page.',
        appearsOn: [home],
        add: 'Choose a property from the list and a tag: the property appears in that tab on the Home page. (Tags can also be set in Onboarded Properties.)',
        edit: 'Changing the tag or end date moves the property between tabs. ' + LIVE,
        delete: 'Removes the tag only: the property stays on the website, it just leaves that tab.',
        tips: ['An end date makes the tag expire by itself.']
    },
    projects: {
        summary: 'Your real-estate projects: the list and every project\'s own landing page.',
        appearsOn: [{ label: 'Projects list', path: '/projects' }],
        add: 'A new project appears in the Projects list and gets its own page when "Published" is on.',
        edit: 'Saving changes the project page and its card. ' + LIVE,
        delete: 'Removes the project and its page for good (links to it stop working). To hide it, switch Published off.',
        tips: ['Real photos and honest facts only: visitors call about what they see here.']
    },
    'project-inquiries': {
        summary: 'People who asked about a project ("Book your share").',
        appearsOn: [],
        add: 'Inquiries arrive from the website by themselves: there is nothing to add.',
        edit: 'Change the status and add a note after you call. Visitors never see this.',
        delete: 'Removes the inquiry from your list for good. Nothing changes on the website.',
        tips: ['Call new inquiries first, then set the status so the team knows.']
    },
    'service-requests': {
        summary: 'Requests from the Home loan and Interior forms.',
        appearsOn: [],
        add: 'Requests arrive from the website by themselves: there is nothing to add.',
        edit: 'Change the status and add a note after you call. Visitors never see this.',
        delete: 'Removes the request from your list for good. Nothing changes on the website.'
    },
    'blog-post': {
        summary: 'The articles of the Blog.',
        appearsOn: [{ label: 'Blog list', path: '/blog' }],
        add: 'A new article is published when Status is on and the publish date has come (set a later date to schedule it).',
        edit: 'Saving updates the article and the blog list. ' + LIVE,
        delete: 'Removes the article and its address stops working. To hide it for a while, switch Status off.',
        tips: ['Add a summary and an image: they show in the list and when the article is shared.']
    },
    'blog-category': {
        summary: 'The categories used to filter the Blog.',
        appearsOn: [{ label: 'Blog list', path: '/blog' }],
        add: 'A new category can be chosen for articles and appears in the Blog filter once it has articles.',
        edit: 'Renaming changes the filter and the article labels. ' + LIVE,
        delete: 'Only delete a category that no article uses: move its articles to another category first.'
    },
    'blog-comment': {
        summary: 'Reader comments on blog articles.',
        appearsOn: [{ label: 'Blog list', path: '/blog' }],
        add: 'Comments arrive from readers: nothing to add. They stay hidden until you approve them.',
        edit: 'Approving a comment makes it appear under the article. ' + LIVE,
        delete: 'Removes the comment for good. Use this for spam.'
    },
    'area-guide-list': {
        summary: 'The area guides (one card and page per neighbourhood).',
        appearsOn: [{ label: 'Area guides', path: '/area-guides' }],
        add: 'A new guide appears as a card and gets its own page. Fill its sections in "Area Guide Details".',
        edit: 'Saving changes the card and the page heading. ' + LIVE,
        delete: 'Removes the guide, its page and its sections. Make sure you really want that.'
    },
    'area-guide-option': {
        summary: 'The section titles inside an area guide (for example Schools, Hospitals, Shopping).',
        appearsOn: [{ label: 'Area guides', path: '/area-guides' }],
        add: 'A new section title becomes available to the guides; add its text in "Area Guide Details".',
        edit: 'Renaming changes the section title in every guide that uses it. ' + LIVE,
        delete: 'Removes the section title, and the text written under it in the guides is lost.'
    },
    'area-guide-detail': {
        summary: 'The text, pictures and video of each section of an area guide.',
        appearsOn: [{ label: 'Area guides', path: '/area-guides' }],
        add: 'A new section appears in the guide you choose, in the order you set.',
        edit: 'Saving changes that section of the guide page. ' + LIVE,
        delete: 'Removes that section from the guide page.',
        tips: ['The text editor keeps headings, lists and links; other formatting is removed.']
    },
    'guide-list': {
        summary: 'The Property Guide topics: how to buy, sell and rent.',
        appearsOn: [{ label: 'Property guide', path: '/real-estate-solutions' }],
        add: 'A new guide topic appears as a tab. Add its steps in "Property Guide Details".',
        edit: 'Saving changes the tab and heading. ' + LIVE,
        delete: 'Removes the topic with its steps from the Property Guide page.'
    },
    'guide-detail': {
        summary: 'The steps of each Property Guide topic.',
        appearsOn: [{ label: 'Property guide', path: '/real-estate-solutions' }],
        add: 'A new step appears in the topic you choose, in the order you set.',
        edit: 'Saving changes that step. ' + LIVE,
        delete: 'Removes the step from the guide.'
    },
    'loan-bank': {
        summary: 'Partner banks with their home-loan rates and terms.',
        appearsOn: [{ label: 'Loan calculator', path: '/loan-calculator' }, { label: 'Home loan', path: '/home-loan' }],
        add: 'A new bank appears in the bank table and in the "choose a bank" step.',
        edit: 'Saving changes its rates and details. Keep rates current: visitors compare them. ' + LIVE,
        delete: 'Removes the bank from both pages.',
        tips: ['Leave a rate empty to show "Ask our advisor" instead of a wrong number.']
    },
    interior: {
        summary: 'Interior design and renovation services.',
        appearsOn: [{ label: 'Interior', path: '/interior' }],
        add: 'A new service appears as a card with its own page.',
        edit: 'Saving changes the card and its page. ' + LIVE,
        delete: 'Removes the service, its page and its details.'
    },
    'interior-info': {
        summary: 'The detail sections of each interior service.',
        appearsOn: [{ label: 'Interior', path: '/interior' }],
        add: 'A new detail section appears on the service page you choose.',
        edit: 'Saving changes that section. ' + LIVE,
        delete: 'Removes the section from the service page.'
    },
    'interior-gallery': {
        summary: 'Pictures of finished interior work.',
        appearsOn: [{ label: 'Interior', path: '/interior' }],
        add: 'A new picture joins the gallery.',
        edit: 'Saving changes the picture or its title. ' + LIVE,
        delete: 'Removes the picture from the gallery.'
    },
    'interior-faq': {
        summary: 'Questions and answers about interior services.',
        appearsOn: [{ label: 'Interior', path: '/interior' }],
        add: 'A new question appears in the Interior FAQ.',
        edit: 'Saving changes the wording. ' + LIVE,
        delete: 'Removes the question.'
    },
    'about-us': {
        summary: 'Everything on the About us page: story, mission, vision, video, numbers, the two leaders, section headings.',
        appearsOn: [{ label: 'About us', path: '/about-us' }],
        add: 'There is one About record: you edit it, you do not add.',
        edit: 'Each panel (story, mission, vision, numbers, leaders, headings) changes its part of the page. ' + LIVE,
        delete: 'There is no delete. An empty panel hides that part of the page.',
        tips: ['Leader photos: use a clear, bright portrait, at least 800 x 800 px.', 'The editors keep headings, bold, lists and links.']
    },
    'why-us': {
        summary: 'The "Why choose us" cards on the About us page.',
        appearsOn: [{ label: 'About us', path: '/about-us' }],
        add: 'A new card appears on the About page when Status is on.',
        edit: 'Saving changes the card. ' + LIVE,
        delete: 'Removes the card for good. To hide it, switch Status off.'
    },
    'our-team': {
        summary: 'The team members shown on the About us page.',
        appearsOn: [{ label: 'About us', path: '/about-us' }],
        add: 'A new person appears in the team section when Status is on.',
        edit: 'Saving changes the name, role or photo. ' + LIVE,
        delete: 'Removes the person for good. To hide, switch Status off.',
        tips: ['Square photos look best: the picture is cropped to a circle.']
    },
    'gallery-album': {
        summary: 'Photo albums of the company (events, office, team).',
        appearsOn: [{ label: 'About us', path: '/about-us' }],
        add: 'A new album can hold pictures (add them in "About Us Gallery"). Switch "Homepage" on to show it on the About page.',
        edit: 'Saving changes the album name and whether it shows. ' + LIVE,
        delete: 'Removes the album and its pictures from the website.'
    },
    'about-us-gallery': {
        summary: 'The pictures inside the photo albums.',
        appearsOn: [{ label: 'About us', path: '/about-us' }],
        add: 'A new picture joins the album you choose.',
        edit: 'Saving changes the picture or its title. ' + LIVE,
        delete: 'Removes the picture from the gallery.'
    },
    'career-values': {
        summary: 'The repeatable Our culture / Our core values cards shown on the Career page.',
        appearsOn: [{ label: 'Career page', path: '/career' }],
        add: 'Add a bilingual value card with optional image and rich text.',
        edit: 'Change the title, content, image, order or visibility of a value card.',
        delete: 'Remove a value card from the Career page.',
        tips: ['Cards are ordered by Order. Inactive cards stay saved but are hidden from visitors.']
    },
    'career-page': {
        summary: 'The public Career introduction. Banner media and copy are managed in Company Banners; values are managed in Career Values; jobs come from Recruitment.',
        appearsOn: [{ label: 'Career', path: '/career' }],
        add: 'There is one Career intro record: you edit it.',
        edit: 'Saving changes the public Career title and introduction. ' + LIVE,
        delete: 'There is no delete.',
        tips: ['Use Company Banners for the Career hero and Career Values for the Our culture / Our core values cards.']
    },
    'contact-page': {
        summary: 'The address, phone, email and map shown on the Contact us page.',
        appearsOn: [{ label: 'Contact us', path: '/contact-us' }],
        add: 'There is one Contact record: you edit it.',
        edit: 'Saving changes the contact details on the page. ' + LIVE,
        delete: 'There is no delete.',
        tips: ['For the map, paste the "Embed a map" link from Google Maps.']
    },
    'contact-form': {
        summary: 'Messages sent through the Contact us form.',
        appearsOn: [],
        add: 'Messages arrive from the website by themselves: nothing to add.',
        edit: 'Mark a message as handled. Visitors never see this.',
        delete: 'Removes the message from your list for good. Nothing changes on the website.'
    },
    'privacy-policy': {
        summary: 'The text of the Privacy policy page.',
        appearsOn: [{ label: 'Privacy policy', path: '/privacy' }],
        add: 'There is one policy: you edit it.',
        edit: 'Saving replaces the policy text and its "last updated" date. ' + LIVE,
        delete: 'There is no delete.',
        tips: ['Have the text checked by your advocate before you change it.']
    },
    'role-permission': {
        summary: 'Who can see and do what in this admin panel.',
        appearsOn: [],
        add: 'Roles are created elsewhere; here you only choose what each role may do.',
        edit: 'Saving changes the access of that role. People get it the next time they sign in.',
        delete: 'Unticking "See" hides the screen for that role; unticking Delete removes the delete icon.',
        tips: ['Give Delete only to people you trust: deleted website content cannot be brought back.']
    }
};
