/**
 * Phone search key: strips formatting characters and returns the last 10 significant digits.
 * This means +880 1712-345678, 01712345678 and 8801712345678 all produce the same key "1712345678",
 * so they match each other in client-side filtering regardless of how they were stored.
 *
 * Partial input is fine: "17123" returns "17123" and will match any phone ending in those digits.
 */
export function phoneKey(phone: string | null | undefined): string {
    if (!phone) return '';
    const digits = phone.replace(/\D/g, '');
    if (!digits) return '';
    // Keep at most the last 10 digits (Bangladeshi subscriber numbers are 10 digits after 0/880)
    return digits.length > 10 ? digits.slice(-10) : digits;
}

/**
 * Puts a stored Bangladeshi phone into international "+880…" form before it is loaded into the country-code picker
 * (ngx-material-intl-tel-input). The picker reads the country from the "+" prefix, so a number saved as
 * "01712345678", "8801712345678" or "1712345678" left the Code box blank on edit instead of selecting Bangladesh.
 * Numbers that already start with "+" and anything we don't recognise are returned unchanged.
 */
export function toIntlPhone(phone: string | null | undefined): string | null {
    if (phone == null) return null;
    const raw = String(phone).trim();
    if (!raw) return null;
    if (raw.startsWith('+')) return raw;

    const digits = raw.replace(/\D/g, '');
    if (raw.startsWith('00') && digits.length > 4) return '+' + digits.slice(2); // 008801712345678
    if (digits.length === 13 && digits.startsWith('880')) return '+' + digits; // 8801712345678
    if (digits.length === 11 && digits.startsWith('01')) return '+88' + digits; // 01712345678
    if (digits.length === 10 && digits.startsWith('1')) return '+880' + digits; // 1712345678
    return raw;
}

/**
 * The digits to look for inside a stored phone's key, from what the user typed: a full number gives its last 10 digits,
 * and a partial one loses its "880" / "0" prefix, because a key never has one. So "01675827778", "+880 1675-827778",
 * "8801675827778" and "1675827778" all give "1675827778", and "01675" gives "1675".
 */
export function phoneSearchKey(search: string | null | undefined): string {
    const digits = (search ?? '').replace(/\D/g, '');
    if (digits.length > 10) return digits.slice(-10);
    if (digits.startsWith('880')) return digits.slice(3);
    if (digits.startsWith('0')) return digits.slice(1);
    return digits;
}

/**
 * Returns true if `stored` phone matches `search` input, ignoring format differences.
 * Requires at least 3 digits in the search to trigger phone-key matching.
 */
export function phoneMatches(stored: string | null | undefined, search: string): boolean {
    if (!stored || !search) return false;
    const searchDigits = search.replace(/\D/g, '');
    if (searchDigits.length >= 3) {
        const key = phoneSearchKey(search);
        return key.length >= 3 && phoneKey(stored).includes(key);
    }
    return stored.toLowerCase().includes(search.toLowerCase());
}

/** PrimeNG filter match mode for table global search: plain "contains", plus phone numbers matched in any format. */
export const TEXT_OR_PHONE = 'textOrPhone';

/**
 * Registers {@link TEXT_OR_PHONE} with PrimeNG's FilterService (call once at start-up). Use it as
 * `table.filterGlobal(term, TEXT_OR_PHONE)` with the phone columns listed in `globalFilterFields`.
 * Phone matching only kicks in from 6 typed digits, so short numbers (ids, sizes) behave like plain "contains".
 */
export function registerTextOrPhoneFilter(filterService: { register(rule: string, fn: (value: unknown, filter: unknown) => boolean): void }): void {
    filterService.register(TEXT_OR_PHONE, (value: unknown, filter: unknown): boolean => {
        if (filter == null || String(filter).trim() === '') return true;
        if (value == null) return false;
        const text = String(value);
        const term = String(filter).trim();
        if (text.toLowerCase().includes(term.toLowerCase())) return true;
        return term.replace(/\D/g, '').length >= 6 && phoneMatches(text, term);
    });
}
