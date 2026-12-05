/**
 * Configuration of the generic website-content screen (`components/cms-crud`). One entry = one admin screen: a list (columns), an
 * add/edit dialog (fields) and the backend endpoint (`api/<endpoint>`, a CmsCrudController). The route's `data.cms` picks the entry.
 * The permission is the backend content key (seeded menus 221-225); the server enforces it as well.
 */
export type CmsFieldType = 'text' | 'textarea' | 'richtext' | 'number' | 'switch' | 'image' | 'select' | 'date' | 'list';

export interface CmsOption {
    label: string;
    value: string | number;
}

export interface CmsField {
    key: string;
    label: string;
    type: CmsFieldType;
    required?: boolean;
    maxLength?: number;
    hint?: string;
    /** website frame of an image field (key of IMAGE_SPECS in shared/components/image-upload/image-specs.ts) */
    spec?: string;
    options?: CmsOption[];
    /** options taken from the master data (areas) */
    source?: 'areas' | 'navParents' | 'onboarded' | 'registrySections' | 'registryBlocks';
    default?: string | number | boolean | null;
    /** put two short fields side by side */
    half?: boolean;
    /** a heading shown above this field (starts a new group in the dialog) */
    group?: string;
    /** type 'list': the columns of one row; the value is saved as a JSON array of rows */
    itemFields?: CmsField[];
}

export interface CmsColumn {
    key: string;
    header: string;
    type?: 'text' | 'image' | 'bool' | 'tag' | 'date';
    width?: string;
}

export interface CmsConfig {
    title: string;
    description: string;
    endpoint: string;
    contentKey: string;
    columns: CmsColumn[];
    fields: CmsField[];
    singular: string;
    /** records come from the website (no "New" button) */
    noCreate?: boolean;
    /** dialog width, default 46rem */
    wide?: boolean;
    /** one record only (company settings): the form is shown on the page itself, there is no list */
    single?: boolean;
    /** where the edited content appears on the public site, shown as a "View on site" link (a path such as /blog) */
    sitePath?: string;
    /** the list is a tree (records point to a parent): show children indented under their parent */
    tree?: { parent: string; group: string; label: string };
    /** column used as the title of a record on phones (default: the first column) */
    cardTitle?: string;
}

const PAGES: CmsOption[] = [
    ['home', 'Home'],
    ['add-property', 'Add property'],
    ['properties', 'Properties'],
    ['projects', 'Projects'],
    ['area-guides', 'Area guides'],
    ['property-guide', 'Property guide'],
    ['loan-calculator', 'Loan calculator'],
    ['land-calculator', 'Land calculator'],
    ['home-loan', 'Home loan'],
    ['interior', 'Interior'],
    ['blog', 'Blog'],
    ['about', 'About us'],
    ['career', 'Career'],
    ['contact', 'Contact us'],
    ['privacy', 'Privacy policy'],
    ['site-closing', 'Shared closing']
].map(([value, label]) => ({ label, value }));
const bool = (key: string, header = 'Status'): CmsColumn => ({ key, header, type: 'bool', width: '8rem' });

export const CMS_CONFIGS: Record<string, CmsConfig> = {
    'page-sections': {
        title: 'Page Sections',
        singular: 'section',
        description: 'Show, hide, reorder and re-word every section of a public page. A section without a row here shows its built-in text.',
        endpoint: 'site-sections',
        contentKey: 'site_sections',
        columns: [
            { key: 'page_key', header: 'Page', type: 'tag', width: '8rem' },
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'section_key', header: 'Section', width: '10rem' },
            { key: 'title_en', header: 'Heading' },
            { key: 'enabled', header: 'Shown', type: 'bool', width: '8rem' }
        ],
        fields: [
            { key: 'page_key', label: 'Page', type: 'select', required: true, options: PAGES, default: 'home', half: true },
            { key: 'section_key', label: 'Section', type: 'select', required: true, source: 'registrySections', half: true, hint: 'Available sections are loaded from the public-content registry.' },
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'enabled', label: 'Show this section', type: 'switch', default: true, half: true },
            { key: 'eyebrow_en', label: 'Small label (English)', type: 'text', maxLength: 200, half: true },
            { key: 'eyebrow_bn', label: 'Small label (Bangla)', type: 'text', maxLength: 200, half: true },
            { key: 'title_en', label: 'Heading (English)', type: 'text', maxLength: 300 },
            { key: 'title_bn', label: 'Heading (Bangla)', type: 'text', maxLength: 300 },
            { key: 'subtitle_en', label: 'Sub-heading (English)', type: 'textarea', maxLength: 1000 },
            { key: 'subtitle_bn', label: 'Sub-heading (Bangla)', type: 'textarea', maxLength: 1000 },
            { key: 'cta_label_en', label: 'Button text (English)', type: 'text', maxLength: 120, half: true },
            { key: 'cta_label_bn', label: 'Button text (Bangla)', type: 'text', maxLength: 120, half: true },
            { key: 'cta_url', label: 'Button link', type: 'text', maxLength: 500, hint: 'e.g. /properties' }
        ]
    },
    'career-values': {
        title: 'Career Values',
        singular: 'value',
        description: 'Manage the dynamic Our culture / Our core values cards shown on the Career page.',
        endpoint: 'career-values',
        contentKey: 'site_blocks',
        wide: true,
        sitePath: '/career',
        columns: [
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'title_en', header: 'Title' },
            { key: 'image', header: 'Image', type: 'image', width: '5rem' },
            bool('status')
        ],
        fields: [
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'status', label: 'Show on Career page', type: 'switch', default: true, half: true },
            { key: 'title_en', label: 'Title (English)', type: 'text', required: true, maxLength: 300, half: true },
            { key: 'title_bn', label: 'Title (Bangla)', type: 'text', maxLength: 300, half: true },
            { key: 'body_en', label: 'Content (English)', type: 'richtext' },
            { key: 'body_bn', label: 'Content (Bangla)', type: 'richtext' },
            { key: 'image', label: 'Image', type: 'image', spec: 'block' }
        ]
    },
    'content-blocks': {
        title: 'Content Blocks',
        singular: 'block',
        description: 'The cards, steps and counters inside a page section (for example the "How Property Index helps" cards on the home page).',
        endpoint: 'site-blocks',
        contentKey: 'site_blocks',
        columns: [
            { key: 'page_key', header: 'Page', type: 'tag', width: '7rem' },
            { key: 'section_key', header: 'Section', width: '11rem' },
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'image', header: 'Image', type: 'image', width: '5rem' },
            { key: 'title_en', header: 'Title' },
            { key: 'value', header: 'Value', width: '8rem' },
            bool('status')
        ],
        fields: [
            { key: 'page_key', label: 'Page', type: 'select', required: true, options: PAGES, default: 'home', half: true },
            { key: 'section_key', label: 'Section', type: 'select', required: true, source: 'registryBlocks', half: true, hint: 'Only block-capable sections are available for the selected page.' },
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'status', label: 'Active', type: 'switch', default: true, half: true },
            { key: 'title_en', label: 'Title (English)', type: 'text', maxLength: 300 },
            { key: 'title_bn', label: 'Title (Bangla)', type: 'text', maxLength: 300 },
            { key: 'subtitle_en', label: 'Small line (English)', type: 'text', maxLength: 1000, half: true },
            { key: 'subtitle_bn', label: 'Small line (Bangla)', type: 'text', maxLength: 1000, half: true },
            { key: 'body_en', label: 'Text (English)', type: 'textarea' },
            { key: 'body_bn', label: 'Text (Bangla)', type: 'textarea' },
            { key: 'icon', label: 'Icon name', type: 'text', maxLength: 60, half: true, hint: 'e.g. shield-check, scale, wallet, key-round, handshake' },
            { key: 'value', label: 'Value', type: 'text', maxLength: 60, half: true, hint: 'a number or short text, e.g. 20000+' },
            { key: 'image', label: 'Image', type: 'image', spec: 'block' },
            { key: 'link_url', label: 'Link', type: 'text', maxLength: 500, hint: 'e.g. /properties?purpose=buy' },
            { key: 'cta_en', label: 'Button text (English)', type: 'text', maxLength: 120, half: true },
            { key: 'cta_bn', label: 'Button text (Bangla)', type: 'text', maxLength: 120, half: true }
        ]
    },
    'area-highlights': {
        title: 'Area Highlights',
        singular: 'area',
        description: 'The areas shown in "Properties by area" on the home page. Featured areas get a big card with a carousel of their newest properties.',
        endpoint: 'area-highlights',
        contentKey: 'area_highlights',
        columns: [
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'image', header: 'Image', type: 'image', width: '5rem' },
            { key: 'name_en', header: 'Area' },
            { key: 'tagline_en', header: 'Tagline' },
            { key: 'is_featured', header: 'Featured', type: 'bool', width: '8rem' },
            bool('status')
        ],
        fields: [
            { key: 'area_id', label: 'Listing area', type: 'select', source: 'areas', hint: 'Which master-data area its listings come from (leave empty for none)' },
            { key: 'name_en', label: 'Name (English)', type: 'text', required: true, maxLength: 150, half: true },
            { key: 'name_bn', label: 'Name (Bangla)', type: 'text', maxLength: 150, half: true },
            { key: 'tagline_en', label: 'Tagline (English)', type: 'text', maxLength: 300 },
            { key: 'tagline_bn', label: 'Tagline (Bangla)', type: 'text', maxLength: 300 },
            { key: 'slug', label: 'Slug', type: 'text', maxLength: 150, half: true, hint: 'Made from the name when empty' },
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'image', label: 'Image (optional)', type: 'image', spec: 'area-highlight' },
            { key: 'is_featured', label: 'Featured card with carousel', type: 'switch', default: false, half: true },
            { key: 'status', label: 'Active', type: 'switch', default: true, half: true }
        ]
    },
    'property-tags': {
        title: 'Website Tags',
        singular: 'tag',
        description: 'Mark published properties as Hot, Urgent or Exclusive for the home page "Our exclusive properties" tabs. Add the public Property ID (for example PI 690).',
        endpoint: 'property-tags',
        contentKey: 'property_tags',
        columns: [
            { key: 'tag', header: 'Tag', type: 'tag', width: '9rem' },
            { key: 'property_id', header: 'Property ID' },
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'ends_at', header: 'Ends', type: 'date', width: '9rem' },
            bool('status')
        ],
        fields: [
            {
                key: 'tag',
                label: 'Tag',
                type: 'select',
                required: true,
                default: 'hot',
                options: [
                    { label: 'Hot property', value: 'hot' },
                    { label: 'Urgent sell', value: 'urgent' },
                    { label: 'Exclusive', value: 'exclusive' }
                ]
            },
            { key: 'property_id', label: 'Property', type: 'select', source: 'onboarded', required: true, hint: 'Choose from the properties that are on the website. Add or change properties in Onboarded Properties.' },
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'ends_at', label: 'Stop showing after (optional)', type: 'date', half: true },
            { key: 'status', label: 'Active', type: 'switch', default: true }
        ]
    },
    testimonials: {
        title: 'Testimonials',
        singular: 'testimonial',
        description: 'Real customer reviews for the home page. The section is hidden while there are none.',
        endpoint: 'testimonials',
        contentKey: 'testimonials',
        columns: [
            { key: 'serial_no', header: 'Order', width: '6rem' },
            { key: 'avatar', header: 'Photo', type: 'image', width: '5rem' },
            { key: 'name', header: 'Name' },
            { key: 'role_en', header: 'Role' },
            { key: 'rating', header: 'Stars', width: '6rem' },
            bool('status')
        ],
        fields: [
            { key: 'name', label: 'Name', type: 'text', required: true, maxLength: 150, half: true },
            { key: 'source', label: 'Source', type: 'text', maxLength: 40, half: true, hint: 'facebook, google, direct ...' },
            { key: 'role_en', label: 'Role (English)', type: 'text', maxLength: 200, half: true, hint: 'e.g. Flat owner, Bashundhara' },
            { key: 'role_bn', label: 'Role (Bangla)', type: 'text', maxLength: 200, half: true },
            { key: 'quote_en', label: 'Review (English)', type: 'textarea' },
            { key: 'quote_bn', label: 'Review (Bangla)', type: 'textarea' },
            { key: 'avatar', label: 'Photo', type: 'image', spec: 'avatar' },
            { key: 'rating', label: 'Stars (1-5)', type: 'number', default: 5, half: true },
            { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
            { key: 'status', label: 'Active', type: 'switch', default: true }
        ]
    }
};

const T = (key: string, label: string, extra: Partial<CmsField> = {}): CmsField => ({ key, label, type: 'text', ...extra });

CMS_CONFIGS['projects'] = {
    title: 'Projects',
    singular: 'project',
    description: 'Projects shown on the website: a list page and a landing page per project (hero in its own colour, key facts, gallery, location, floor plans, lead form).',
    endpoint: 'projects',
    contentKey: 'projects',
    wide: true,
    columns: [
        { key: 'serial_no', header: 'Order', width: '6rem' },
        { key: 'hero_image', header: 'Image', type: 'image', width: '5rem' },
        { key: 'title_en', header: 'Project' },
        { key: 'project_status', header: 'Stage', type: 'tag', width: '9rem' },
        { key: 'location_en', header: 'Location' },
        { key: 'is_featured', header: 'Featured', type: 'bool', width: '8rem' },
        { key: 'status', header: 'Published', type: 'bool', width: '8rem' }
    ],
    fields: [
        T('title_en', 'Title (English)', { required: true, maxLength: 300, half: true, group: 'Basics' }),
        T('title_bn', 'Title (Bangla)', { maxLength: 300, half: true }),
        T('slug', 'Web address (slug)', { maxLength: 150, half: true, hint: 'Made from the title when empty, e.g. shornalir-shorno' }),
        {
            key: 'project_status',
            label: 'Stage',
            type: 'select',
            required: true,
            default: 'ongoing',
            half: true,
            options: [
                { label: 'Upcoming', value: 'upcoming' },
                { label: 'Ongoing', value: 'ongoing' },
                { label: 'Completed', value: 'completed' }
            ]
        },
        T('tagline_en', 'Tagline (English)', { maxLength: 400 }),
        T('tagline_bn', 'Tagline (Bangla)', { maxLength: 400 }),
        { key: 'summary_en', label: 'About (English)', type: 'textarea' },
        { key: 'summary_bn', label: 'About (Bangla)', type: 'textarea' },
        { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
        { key: 'is_featured', label: 'Featured (shown first)', type: 'switch', default: false, half: true },
        { key: 'status', label: 'Published on the website', type: 'switch', default: true },

        T('location_en', 'Area (English)', { maxLength: 200, half: true, group: 'Location', hint: 'e.g. Bashundhara R/A, Dhaka' }),
        T('location_bn', 'Area (Bangla)', { maxLength: 200, half: true }),
        T('address_en', 'Address / sales office (English)', { maxLength: 500 }),
        T('address_bn', 'Address / sales office (Bangla)', { maxLength: 500 }),
        T('map_url', 'Google Maps embed link', { maxLength: 1000, hint: 'Maps > Share > Embed a map > copy the src link (https://www.google.com/maps/embed?...)' }),

        { key: 'hero_image', label: 'Hero image', type: 'image', group: 'Look and files', spec: 'project-hero' },
        T('theme_color', 'Brand colour', { maxLength: 20, half: true, hint: 'Hex, e.g. #0b4d2e (hero and accents)' }),
        T('hero_video', 'Hero video link (optional)', { maxLength: 500, half: true }),
        T('brochure_url', 'Brochure link (PDF)', { maxLength: 500 }),

        T('land_size', 'Land size', { maxLength: 100, half: true, group: 'Key facts', hint: 'e.g. 7.5 Katha (12.40 Decimal)' }),
        T('apartment_size', 'Apartment size', { maxLength: 100, half: true, hint: 'e.g. 1648 Sqft.' }),
        T('building_size', 'Building size', { maxLength: 100, half: true, hint: 'e.g. G+M+7 Storied' }),
        { key: 'bedrooms', label: 'Bedrooms', type: 'number', half: true },
        { key: 'bathrooms', label: 'Bathrooms', type: 'number', half: true },
        { key: 'balconies', label: 'Balconies', type: 'number', half: true },
        { key: 'has_parking', label: 'Has parking', type: 'switch', default: false, half: true },
        T('handover_en', 'Handover (English)', { maxLength: 100, half: true, hint: 'e.g. December 2027' }),
        T('handover_bn', 'Handover (Bangla)', { maxLength: 100, half: true }),
        { key: 'starting_price', label: 'Starting price (BDT)', type: 'number', half: true, hint: 'Leave 0 to hide' },
        T('price_note_en', 'Price note (English)', { maxLength: 200, half: true }),
        T('price_note_bn', 'Price note (Bangla)', { maxLength: 200, half: true }),
        T('contact_phone', 'Phone for this project', { maxLength: 30, half: true, hint: 'Default: the company number' }),
        T('contact_whatsapp', 'WhatsApp for this project', { maxLength: 30, half: true }),

        {
            key: 'specs_json', label: 'More key facts', type: 'list', group: 'Lists',
            itemFields: [T('label_en', 'Label (English)'), T('label_bn', 'Label (Bangla)'), T('value_en', 'Value (English)'), T('value_bn', 'Value (Bangla)'), T('icon', 'Icon name', { hint: 'e.g. land-plot, building-2' })]
        },
        { key: 'distances_json', label: 'Prime location: distances', type: 'list', itemFields: [T('place_en', 'Place (English)'), T('place_bn', 'Place (Bangla)'), T('time_en', 'Time (English)', { hint: 'e.g. 5 minutes drive' }), T('time_bn', 'Time (Bangla)')] },
        { key: 'floor_plans_json', label: 'Floor plans', type: 'list', itemFields: [T('label_en', 'Name (English)', { hint: 'e.g. Floor (1st to 7th)' }), T('label_bn', 'Name (Bangla)'), { key: 'image', label: 'Plan image', type: 'image', spec: 'project-plan' }] },
        { key: 'gallery_json', label: 'Gallery', type: 'list', itemFields: [{ key: 'image', label: 'Image', type: 'image', spec: 'project-gallery' }, T('caption_en', 'Caption (English)'), T('caption_bn', 'Caption (Bangla)')] },
        { key: 'highlights_json', label: 'Why this project (highlights)', type: 'list', itemFields: [T('title_en', 'Title (English)'), T('title_bn', 'Title (Bangla)'), T('body_en', 'Text (English)'), T('body_bn', 'Text (Bangla)'), T('icon', 'Icon name', { hint: 'e.g. shield-check, key-round' })] },

        T('meta_description', 'Search-engine description', { maxLength: 300, group: 'SEO' })
    ]
};

CMS_CONFIGS['project-inquiries'] = {
    title: 'Project Inquiries',
    singular: 'inquiry',
    description: 'People who asked about a project ("Book your share" on a project page). Call them, then change the status and add a note.',
    endpoint: 'project-inquiries',
    contentKey: 'project_inquiries',
    noCreate: true,
    columns: [
        { key: 'created_at', header: 'Received', type: 'date', width: '9rem' },
        { key: 'name', header: 'Name' },
        { key: 'phone', header: 'Phone', width: '10rem' },
        { key: 'project_title', header: 'Project' },
        { key: 'inquiry_status', header: 'Status', type: 'tag', width: '9rem' },
        { key: 'message', header: 'Message' }
    ],
    fields: [
        T('name', 'Name', { required: true, maxLength: 120, half: true }),
        T('phone', 'Phone', { required: true, maxLength: 30, half: true }),
        T('email', 'Email', { maxLength: 200, half: true }),
        T('project_title', 'Project', { maxLength: 300, half: true }),
        { key: 'message', label: 'Message', type: 'textarea' },
        {
            key: 'inquiry_status',
            label: 'Status',
            type: 'select',
            required: true,
            default: 'New',
            options: [
                { label: 'New', value: 'New' },
                { label: 'Contacted', value: 'Contacted' },
                { label: 'Closed', value: 'Closed' }
            ]
        },
        { key: 'note', label: 'Staff note', type: 'textarea' }
    ]
};

CMS_CONFIGS['service-requests'] = {
    title: 'Service Requests',
    singular: 'request',
    description: 'Home loan applications and interior requests from the website. Call the person, then change the status and add a note.',
    endpoint: 'service-requests',
    contentKey: 'service_requests',
    noCreate: true,
    columns: [
        { key: 'created_at', header: 'Received', type: 'date', width: '9rem' },
        { key: 'kind', header: 'Type', width: '8rem' },
        { key: 'name', header: 'Name' },
        { key: 'phone', header: 'Phone', width: '10rem' },
        { key: 'bank_name', header: 'Bank' },
        { key: 'property_id', header: 'Property', width: '8rem' },
        { key: 'interior_title', header: 'Interior service' },
        { key: 'lead_status', header: 'Status', type: 'tag', width: '9rem' }
    ],
    fields: [
        T('kind', 'Type (home_loan / interior)', { maxLength: 20, half: true }),
        T('name', 'Name', { required: true, maxLength: 120, half: true }),
        T('phone', 'Phone', { required: true, maxLength: 30, half: true }),
        T('email', 'Email', { maxLength: 200, half: true }),
        T('preferred_time', 'Best time to call', { maxLength: 60, half: true }),
        T('property_id', 'Property ID', { maxLength: 50, half: true }),
        T('property_title', 'Property', { maxLength: 300 }),
        T('bank_name', 'Bank', { maxLength: 200, half: true }),
        { key: 'loan_amount', label: 'Loan amount (BDT)', type: 'number', half: true },
        { key: 'monthly_income', label: 'Monthly income (BDT)', type: 'number', half: true },
        T('profession', 'Profession', { maxLength: 100, half: true }),
        T('interior_title', 'Interior service', { maxLength: 500 }),
        T('space_type', 'Type of space', { maxLength: 60, half: true }),
        T('location', 'Location', { maxLength: 200, half: true }),
        { key: 'size_sqft', label: 'Size (sq ft)', type: 'number', half: true },
        T('budget', 'Budget', { maxLength: 100, half: true }),
        { key: 'message', label: 'Message', type: 'textarea' },
        {
            key: 'lead_status',
            label: 'Status',
            type: 'select',
            required: true,
            default: 'New',
            options: [
                { label: 'New', value: 'New' },
                { label: 'Contacted', value: 'Contacted' },
                { label: 'In progress', value: 'InProgress' },
                { label: 'Done', value: 'Done' },
                { label: 'Closed', value: 'Closed' }
            ]
        },
        { key: 'note', label: 'Staff note', type: 'textarea' }
    ]
};

// ── Site setup: company details, header / footer menus, per-page SEO and banner texts ─────────────────────────────────────────────

const SOCIAL_OPTIONS: CmsOption[] = ['facebook', 'youtube', 'instagram', 'linkedin', 'x'].map((v) => ({ label: v === 'x' ? 'X (Twitter)' : v[0].toUpperCase() + v.slice(1), value: v }));

CMS_CONFIGS['site-settings'] = {
    title: 'Site Settings',
    singular: 'settings',
    description: "Company details used all over the public website: footer, advisor Call / WhatsApp buttons, social links. Empty fields keep the website's built-in value.",
    endpoint: 'site-settings',
    contentKey: 'site_settings',
    single: true,
    sitePath: '/',
    columns: [{ key: 'company_name_en', header: 'Company' }],
    fields: [
        T('company_name_en', 'Company name (English)', { maxLength: 150, half: true, group: 'Company' }),
        T('company_name_bn', 'Company name (Bangla)', { maxLength: 150, half: true }),
        { key: 'footer_about_en', label: 'Footer introduction (English)', type: 'textarea', maxLength: 500, hint: 'Two lines under the logo in the footer.' },
        { key: 'footer_about_bn', label: 'Footer introduction (Bangla)', type: 'textarea', maxLength: 500 },
        T('footer_tagline_en', 'Footer tagline (English)', { maxLength: 300, half: true }),
        T('footer_tagline_bn', 'Footer tagline (Bangla)', { maxLength: 300, half: true }),
        { key: 'default_og_image', label: 'Default share image', type: 'image', spec: 'og', hint: 'Shown when a page is shared on Facebook / WhatsApp and the page has no image of its own. 1200 x 630 px works best.' },

        T('advisor_phone', 'Advisor phone (Call button)', { maxLength: 30, half: true, group: 'Advisor line', hint: 'Digits only, e.g. 01619913922. Shown on every property and in the footer.' }),
        T('whatsapp_number', 'WhatsApp number', { maxLength: 30, half: true, hint: 'Empty = same as the advisor phone.' }),
        T('email', 'Email', { maxLength: 255, half: true }),
        T('map_url', 'Google Maps link', { maxLength: 500, half: true }),

        { key: 'address_en', label: 'Office address (English)', type: 'textarea', group: 'Office' },
        { key: 'address_bn', label: 'Office address (Bangla)', type: 'textarea' },
        {
            key: 'phones_json',
            label: 'Phone numbers shown in the footer',
            type: 'list',
            itemFields: [T('label', 'Label', { hint: 'e.g. Advisor, Office' }), T('number', 'Phone number', { hint: 'e.g. +880 1619-913922' })]
        },
        {
            key: 'hours_json',
            label: 'Opening hours',
            type: 'list',
            itemFields: [T('days_en', 'Days (English)', { hint: 'e.g. Saturday - Thursday' }), T('days_bn', 'Days (Bangla)'), T('time_en', 'Time (English)', { hint: 'e.g. 10:00 AM - 7:00 PM' }), T('time_bn', 'Time (Bangla)')]
        },

        {
            key: 'socials_json',
            label: 'Social media links',
            type: 'list',
            group: 'Social media',
            itemFields: [{ key: 'id', label: 'Network', type: 'select', options: SOCIAL_OPTIONS }, T('label', 'Name for screen readers', { hint: 'e.g. Facebook' }), T('url', 'Page link', { hint: 'https://...' })]
        }
    ]
};

const NAV_ICONS: CmsOption[] = ['building', 'key', 'trees', 'hourglass', 'hardhat', 'badge', 'map', 'book', 'calculator', 'ruler', 'landmark', 'sofa', 'info', 'briefcase', 'mail', 'newspaper', 'plus', 'grid', 'home', 'store'].map((v) => ({ label: v, value: v }));

CMS_CONFIGS['navigation'] = {
    title: 'Navigation',
    singular: 'menu item',
    description:
        'The website header and footer menus. A top item with sub-items becomes a dropdown; sub-items with their own sub-items become the wide Properties-style panel. Footer: top items are the column headings, sub-items the links.',
    endpoint: 'nav-items',
    contentKey: 'navigation',
    tree: { parent: 'parent_id', group: 'location', label: 'label_en' },
    cardTitle: 'label_en',
    columns: [
        { key: 'label_en', header: 'Label' },
        { key: 'location', header: 'Menu', type: 'tag', width: '7rem' },
        { key: 'href', header: 'Link' },
        { key: 'serial_no', header: 'Order', width: '6rem' },
        { key: 'status', header: 'Shown', type: 'bool', width: '8rem' }
    ],
    fields: [
        { key: 'location', label: 'Menu', type: 'select', required: true, default: 'header', half: true, options: [{ label: 'Header', value: 'header' }, { label: 'Footer', value: 'footer' }] },
        { key: 'parent_id', label: 'Goes under', type: 'select', source: 'navParents', half: true, hint: 'Empty = a top-level item.' },
        T('label_en', 'Label (English)', { required: true, maxLength: 150, half: true }),
        T('label_bn', 'Label (Bangla)', { maxLength: 150, half: true }),
        T('description_en', 'Short description (English)', { maxLength: 300, half: true, hint: 'Shown under the label in dropdowns.' }),
        T('description_bn', 'Short description (Bangla)', { maxLength: 300, half: true }),
        T('href', 'Link', { maxLength: 500, hint: 'A page of the site such as /blog or /properties?purpose=buy, or a full https:// address. Empty for a heading that only groups items.' }),
        { key: 'icon', label: 'Icon', type: 'select', options: NAV_ICONS, half: true, hint: 'Shown in dropdowns.' },
        { key: 'serial_no', label: 'Order', type: 'number', default: 1, half: true },
        { key: 'new_tab', label: 'Open in a new tab', type: 'switch', default: false, half: true },
        { key: 'status', label: 'Show on the website', type: 'switch', default: true, half: true }
    ]
};

export const PAGE_TEXT_PAGES: CmsOption[] = (
    [
        ['home', 'Home'],
        ['properties', 'Properties list'],
        ['projects', 'Projects'],
        ['area-guides', 'Area guides'],
        ['property-guide', 'Property guide'],
        ['loan-calculator', 'Loan calculator'],
        ['land-calculator', 'Land calculator'],
        ['home-loan', 'Home loan'],
        ['interior', 'Interior'],
        ['blog', 'Blog'],
        ['about', 'About us'],
        ['career', 'Career'],
        ['contact', 'Contact us'],
        ['add-property', 'Add property'],
        ['privacy', 'Privacy policy']
    ] as [string, string][]
).map(([value, label]) => ({ label, value }));

CMS_CONFIGS['page-texts'] = {
    title: 'Page Texts',
    singular: 'page',
    description: 'The search-engine title, share image and optional page introduction. Banner label, heading and sub-heading are managed in Page Banners.',
    endpoint: 'page-meta',
    contentKey: 'page_meta',
    wide: true,
    cardTitle: 'page_key',
    columns: [
        { key: 'page_key', header: 'Page', type: 'tag', width: '11rem' },
        { key: 'seo_title_en', header: 'Search-engine title' },
        { key: 'intro_en', header: 'Page introduction' }
    ],
    fields: [
        { key: 'page_key', label: 'Page', type: 'select', required: true, options: PAGE_TEXT_PAGES, default: 'home', group: 'Page' },

        T('seo_title_en', 'Search-engine title (English)', { maxLength: 200, half: true, group: 'Search engines (Google, social sharing)', hint: 'About 55 characters. Shown as the blue link in Google.' }),
        T('seo_title_bn', 'Search-engine title (Bangla)', { maxLength: 200, half: true }),
        { key: 'seo_description_en', label: 'Description (English)', type: 'textarea', maxLength: 500, half: true, hint: 'About 150 characters.' },
        { key: 'seo_description_bn', label: 'Description (Bangla)', type: 'textarea', maxLength: 500, half: true },
        { key: 'og_image', label: 'Share image for this page', type: 'image', spec: 'og', hint: 'Empty = the default share image from Site Settings.' },

        { key: 'intro_en', label: 'Intro text (English)', type: 'richtext', group: 'Intro text (optional)', hint: 'Shown on the page when filled in.' },
        { key: 'intro_bn', label: 'Intro text (Bangla)', type: 'richtext' }
    ]
};
