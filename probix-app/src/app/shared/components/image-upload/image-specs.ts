/**
 * What the public website needs from each uploaded picture: the frame it is shown in (checked against pindex-web, Oct 2026), the size to upload
 * and where it appears. The upload box uses this to draw a preview frame with the SAME ratio as the website, and to warn when a picture would be
 * cropped a lot or is too small. Change an entry here when the website changes a frame.
 */
export interface ImageSpec {
    /** CSS aspect-ratio of the frame on the website, "width / height" */
    ratio: string;
    /** the same, as editors say it */
    label: string;
    /** recommended upload size */
    size: string;
    /** how the website fits the picture: cover = fills the frame (edges are cropped), contain = the whole picture is shown */
    fit: 'cover' | 'contain';
    /** where it shows */
    where: string;
    round?: boolean;
    /** smallest width that still looks sharp */
    minWidth: number;
    note?: string;
}

export const IMAGE_SPECS: Record<string, ImageSpec> = {
    'about-story': { ratio: '4 / 3', label: '4:3 landscape', size: '1200 x 900 px', fit: 'cover', where: 'About us, "Our story"', minWidth: 800 },
    'about-mv': { ratio: '2 / 1', label: '2:1 wide', size: '1200 x 600 px', fit: 'cover', where: 'About us, Mission and Vision cards', minWidth: 800 },
    'about-leader': { ratio: '4 / 5', label: '4:5 portrait', size: '800 x 1000 px', fit: 'cover', where: 'About us, "The people who lead us"', minWidth: 600, note: 'Keep the face in the upper middle: the bottom and sides can be cropped.' },
    'about-banner': { ratio: '16 / 5', label: '16:5 very wide', size: '1920 x 600 px', fit: 'cover', where: 'Not used by the new website: set the About banner in Company Banners', minWidth: 1200 },
    'why-us': { ratio: '1 / 1', label: 'square icon', size: '256 x 256 px, PNG with a transparent background', fit: 'contain', where: 'About us, "What we stand for" cards', minWidth: 96 },
    team: { ratio: '1 / 1', label: '1:1 square', size: '600 x 600 px', fit: 'cover', where: 'About us, team', minWidth: 400, round: true },
    gallery: { ratio: '4 / 3', label: '4:3 landscape', size: '1200 x 900 px', fit: 'cover', where: 'About us, gallery', minWidth: 800 },
    blog: { ratio: '16 / 9', label: '16:9 landscape', size: '1600 x 900 px', fit: 'cover', where: 'Blog article header (the list cards crop it to 16:10)', minWidth: 1000 },
    'area-card': { ratio: '16 / 10', label: '16:10 landscape', size: '1200 x 750 px', fit: 'cover', where: 'Area guides list card', minWidth: 800 },
    'area-wide': { ratio: '2 / 1', label: '2:1 wide', size: '1600 x 800 px', fit: 'cover', where: 'Area guide page and its sections', minWidth: 1000 },
    guide: { ratio: '16 / 9', label: '16:9 landscape', size: '1600 x 900 px', fit: 'cover', where: 'Property guide topic and steps', minWidth: 1000 },
    'interior-service': { ratio: '16 / 9', label: '16:9 landscape', size: '1600 x 900 px', fit: 'cover', where: 'Interior service card and page', minWidth: 1000 },
    'interior-info': { ratio: '16 / 10', label: '16:10 landscape', size: '1200 x 750 px', fit: 'cover', where: 'Interior service page sections', minWidth: 800 },
    'interior-gallery': { ratio: '4 / 3', label: '4:3 landscape', size: '1200 x 900 px', fit: 'cover', where: 'Interior gallery', minWidth: 800 },
    career: { ratio: '4 / 3', label: '4:3 landscape', size: '1200 x 900 px', fit: 'cover', where: 'Career page', minWidth: 800 },
    logo: { ratio: '3 / 2', label: '3:2 logo', size: '480 x 320 px, PNG with a transparent background', fit: 'contain', where: 'Partner strip, loan calculator and home loan bank lists', minWidth: 240, note: 'The whole logo is shown, nothing is cropped.' },
    avatar: { ratio: '1 / 1', label: '1:1 square', size: '400 x 400 px', fit: 'cover', where: 'Home page, customer reviews', minWidth: 200, round: true },
    block: { ratio: '4 / 3', label: '4:3 landscape', size: '1200 x 900 px', fit: 'cover', where: 'Content block card', minWidth: 600 },
    'area-highlight': { ratio: '16 / 10', label: '16:10 landscape', size: '1200 x 750 px', fit: 'cover', where: 'Home page, "Find your home in the area you love"', minWidth: 800 },
    'project-hero': { ratio: '16 / 11', label: '16:11 landscape', size: '1600 x 1100 px', fit: 'cover', where: 'Projects list card and the project page header', minWidth: 1000 },
    'project-plan': { ratio: '4 / 3', label: '4:3 landscape', size: '1600 x 1200 px', fit: 'contain', where: 'Project floor plans', minWidth: 1000, note: 'The whole plan is shown.' },
    'project-gallery': { ratio: '4 / 3', label: '4:3 landscape', size: '1600 x 1200 px', fit: 'cover', where: 'Project gallery', minWidth: 1000 },
    og: { ratio: '1.91 / 1', label: '1.91:1 share picture', size: '1200 x 630 px', fit: 'cover', where: 'The preview when a page is shared on Facebook or WhatsApp', minWidth: 1000 },
    'banner-slide': { ratio: '16 / 5', label: '16:5 very wide', size: '1920 x 600 px', fit: 'cover', where: 'Top banner of the page, behind the heading', minWidth: 1400, note: 'Keep the important part in the middle: the heading sits on the left and the edges are cropped on phones.' },
    poster: { ratio: '16 / 9', label: '16:9 landscape', size: '1600 x 900 px', fit: 'cover', where: 'Shown while the banner video loads', minWidth: 1000 }
};
