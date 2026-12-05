import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { PageGuideComponent } from '@/shared/components/page-guide/page-guide';
import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { ActivatedRoute } from '@angular/router';
import { FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { ToolbarModule } from 'primeng/toolbar';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { ToastModule } from 'primeng/toast';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { RichText } from '@/shared/components/rich-text/rich-text';
import { ImageUpload } from '@/shared/components/image-upload/image-upload';
import { MenuStore } from '@/store/user/menu.store';
import { MasterDataStore } from '@/store/master/master-data.store';
import { environment } from '@/environments/environment';
import { WebsiteUploadService } from '../../services/website-upload.service';
import { ApiResponse } from '../../services/faq.service';
import { CMS_CONFIGS, CmsColumn, CmsConfig, CmsField, CmsOption } from '../../cms-config';

type Row = Record<string, any>;

/**
 * One screen for every small website-content table (page sections, content blocks, area highlights, website tags, testimonials).
 * The route's `data.cms` selects its entry in `cms-config.ts`; the list, dialog and permissions are all driven by that config.
 */
@Component({
    selector: 'app-cms-crud',
    imports: [PageGuideComponent, CommonModule, FormsModule, ReactiveFormsModule, TableModule, ButtonModule, ToolbarModule, DialogModule, InputTextModule, TextareaModule, InputNumberModule, SelectModule, ToggleSwitchModule, ToastModule, ConfirmDialogModule, IconFieldModule, InputIconModule, TagModule, RichText, ImageUpload],
    providers: [MessageService, ConfirmationService],
    templateUrl: './cms-crud.html'
})
export class CmsCrud implements OnInit {
    private http = inject(HttpClient);
    private route = inject(ActivatedRoute);
    private fb = inject(FormBuilder);
    private upload = inject(WebsiteUploadService);
    private message = inject(MessageService);
    private confirmation = inject(ConfirmationService);
    private master = inject(MasterDataStore);
    menuStore = inject(MenuStore);

    /** key of this screen's "How this works" entry */
    guideKey = this.route.snapshot.data['cms'] ?? '';
    cfg!: CmsConfig;
    items: Row[] = [];
    loading = false;
    uploading = false;
    saving = false;
    dialog = false;
    form!: FormGroup;
    editing: Row | null = null;
    viewing: Row | null = null;
    /** the rows of every 'list' field being edited (saved as JSON) */
    lists: Record<string, Row[]> = {};

    /** text typed in the search box (filters the table and the phone card list) */
    query = '';
    /** phones show this many cards, "Show more" adds another page */
    cardLimit = 20;

    /** properties that are on the website (PI code + short description), for the Website Tags dropdown */
    onboardedOptions = signal<CmsOption[]>([]);
    registry: { key: string; label: string; owner: string; sections: { key: string; owner: string; kind: string; supportsBlocks: boolean }[] }[] = [];

    private areas = computed<CmsOption[]>(() => this.master.items().areas.map((a) => ({ label: a.name, value: a.id })));

    ngOnInit(): void {
        this.cfg = CMS_CONFIGS[this.route.snapshot.data['cms']] ?? CMS_CONFIGS['testimonials'];
        this.buildForm();
        this.load();
        this.loadRegistry();
        if (this.cfg.fields.some((f) => f.source === 'onboarded')) this.loadOnboarded();
    }

    private loadRegistry(): void {
        this.http.get<ApiResponse<typeof this.registry>>(`${environment.apiBaseUrl}/public/site/registry`).subscribe({
            next: (res) => (this.registry = res.success && res.data ? res.data : []),
            error: () => (this.registry = [])
        });
    }

    private loadOnboarded(): void {
        this.http.get<ApiResponse<CmsOption[]>>(`${environment.apiBaseUrl}/website-properties/options`).subscribe({
            next: (res) => this.onboardedOptions.set(res.success && res.data ? res.data : []),
            error: () => this.message.add({ severity: 'warn', summary: 'Properties', detail: 'The property list could not be loaded.' })
        });
    }

    can(type: 'write' | 'delete'): boolean {
        return this.menuStore.hasPermission(this.cfg.contentKey, type);
    }

    private url(path = ''): string {
        return `${environment.apiBaseUrl}/${this.cfg.endpoint}${path ? '/' + path : ''}`;
    }

    optionsOf(f: CmsField): CmsOption[] {
        if (f.source === 'areas') return this.areas();
        if (f.source === 'onboarded') {
            const opts = this.onboardedOptions();
            const cur = this.form?.get(f.key)?.value;
            // a tag on a property that is no longer listed still shows its code
            return cur && !opts.some((o) => o.value === cur) ? [{ label: String(cur), value: cur }, ...opts] : opts;
        }
        if (f.source === 'navParents') return this.navParents();
        if (f.source === 'registrySections' || f.source === 'registryBlocks') {
            const opts = this.registryOptions(f.source, this.form?.get('page_key')?.value);
            const cur = this.form?.get(f.key)?.value;
            // a row saved before keys were enforced still shows its key, flagged so the editor moves it to a registered one
            return cur && !opts.some((o) => o.value === cur) ? [{ label: `${cur} (not registered)`, value: cur }, ...opts] : opts;
        }
        return f.options ?? [];
    }

    private registryOptions(source: 'registrySections' | 'registryBlocks', page: unknown): CmsOption[] {
        const definition = this.registry.find((p) => p.key === page);
        return (definition?.sections ?? []).filter((s) => (source === 'registrySections' ? s.kind === 'section' : s.supportsBlocks)).map((s) => ({ label: `${s.key} (${s.owner})`, value: s.key }));
    }

    private buildForm(): void {
        const controls: Record<string, unknown[]> = {};
        for (const f of this.cfg.fields) {
            const validators = [];
            if (f.required) validators.push(Validators.required);
            if (f.maxLength) validators.push(Validators.maxLength(f.maxLength));
            controls[f.key] = [f.default ?? (f.type === 'switch' ? false : f.type === 'number' ? 0 : ''), validators];
        }
        this.form = this.fb.group(controls);

        // choosing another page clears a section that page does not have (only on a user change, not when a record is loaded)
        const sectionField = this.cfg.fields.find((f) => f.source === 'registrySections' || f.source === 'registryBlocks');
        const pageControl = this.form.get('page_key');
        if (sectionField && pageControl) {
            pageControl.valueChanges.subscribe((page) => {
                const section = this.form.get(sectionField.key);
                if (!section || !pageControl.dirty || !this.registry.length) return;
                const ok = this.registryOptions(sectionField.source as 'registrySections' | 'registryBlocks', page).some((o) => o.value === section.value);
                if (!ok && section.value) section.setValue('');
            });
        }
    }

    load(): void {
        this.loading = true;
        this.http.get<ApiResponse<Row[]>>(this.url()).subscribe({
            next: (res) => {
                this.items = res.success && res.data ? res.data : [];
                this.loading = false;
                if (this.cfg.single) this.items.length ? this.edit(this.items[0], false) : this.openNew(false);
            },
            error: (e) => {
                this.loading = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to view this." : 'Failed to load.' });
            }
        });
    }

    onSearch(event: Event): void {
        this.query = (event.target as HTMLInputElement).value;
        this.cardLimit = 20;
    }

    /** the rows to show: filtered by the search box, and in tree order (children under their parent) for tree screens */
    get shown(): Row[] {
        const q = this.query.trim().toLowerCase();
        const rows = this.cfg.tree ? this.treeRows() : this.items;
        return q ? rows.filter((r) => Object.values(r).some((v) => typeof v === 'string' && v.toLowerCase().includes(q))) : rows;
    }

    /** flat list in tree order; every row gets `_depth` (0 = top level) */
    private treeRows(): Row[] {
        const t = this.cfg.tree!;
        const out: Row[] = [];
        const walk = (loc: string, parent: number | null, depth: number) => {
            const kids = this.items.filter((r) => r[t.group] === loc && (r[t.parent] ?? null) === parent).sort((a, b) => (a['serial_no'] ?? 0) - (b['serial_no'] ?? 0) || a['id'] - b['id']);
            for (const k of kids) {
                out.push({ ...k, _depth: depth });
                walk(loc, k['id'], depth + 1);
            }
        };
        for (const loc of ['header', 'footer']) walk(loc, null, 0);
        return out;
    }

    /** menu items a new/edited item may go under: same menu, not itself or below itself, at most two levels deep */
    private navParents(): CmsOption[] {
        const t = this.cfg.tree;
        if (!t) return [];
        const loc = this.form.get(t.group)?.value;
        const self = this.editing?.['id'];
        const below = new Set<number>();
        if (self) {
            const add = (id: number) => this.items.filter((r) => r[t.parent] === id).forEach((c) => (below.add(c['id']), add(c['id'])));
            below.add(self);
            add(self);
        }
        return this.treeRows()
            .filter((r) => r[t.group] === loc && r['_depth'] < 2 && !below.has(r['id']))
            .map((r) => ({ label: ' '.repeat(r['_depth']) + r[t.label], value: r['id'] }));
    }

    /** "View on site" link of this screen */
    siteUrl(): string {
        return `${environment.siteUrl}${this.cfg.sitePath ?? ''}`;
    }

    /** closes the form; asks first when something was typed */
    cancel(): void {
        if (!this.form.dirty) {
            this.dialog = false;
            return;
        }
        this.confirmation.confirm({
            message: 'Close without saving? Your changes will be lost.',
            header: 'Unsaved changes',
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: 'Discard',
            rejectLabel: 'Keep editing',
            accept: () => (this.dialog = false)
        });
    }

    cardTitle(row: Row): string {
        return String(row[this.cfg.cardTitle ?? this.cfg.columns[0].key] ?? '');
    }

    /** the other columns of a record, for the phone card */
    cardColumns(): CmsColumn[] {
        const title = this.cfg.cardTitle ?? this.cfg.columns[0].key;
        return this.cfg.columns.filter((c) => c.key !== title).slice(0, 4);
    }

    openNew(open = true, preset: Row = {}): void {
        this.editing = null;
        const defaults: Row = {};
        for (const f of this.cfg.fields) defaults[f.key] = f.default ?? (f.type === 'switch' ? false : f.type === 'number' ? 0 : '');
        this.form.reset({ ...defaults, ...preset });
        this.lists = {};
        for (const f of this.cfg.fields) if (f.type === 'list') this.lists[f.key] = [];
        this.dialog = open;
    }

    /** a new menu item under `parent` (navigation tree) */
    addChild(parent: Row): void {
        const t = this.cfg.tree!;
        this.openNew(true, { [t.group]: parent[t.group], [t.parent]: parent['id'] });
    }

    edit(row: Row, open = true): void {
        this.editing = row;
        const values: Row = {};
        for (const f of this.cfg.fields) values[f.key] = row[f.key] ?? (f.type === 'switch' ? false : f.type === 'number' ? 0 : '');
        this.form.reset(values);
        this.lists = {};
        for (const f of this.cfg.fields) if (f.type === 'list') this.lists[f.key] = this.parseList(row[f.key]);
        this.dialog = open;
    }

    view(row: Row): void {
        this.viewing = row;
    }

    parseList(raw: unknown): Row[] {
        if (typeof raw !== 'string' || !raw.trim()) return [];
        try {
            const v = JSON.parse(raw);
            return Array.isArray(v) ? v : [];
        } catch {
            return [];
        }
    }

    addRow(key: string): void {
        (this.lists[key] ??= []).push({});
    }

    removeRow(key: string, index: number): void {
        this.lists[key].splice(index, 1);
    }

    moveRow(key: string, index: number, by: -1 | 1): void {
        const list = this.lists[key];
        const to = index + by;
        if (to < 0 || to >= list.length) return;
        [list[index], list[to]] = [list[to], list[index]];
    }

    uploadRow(event: Event, row: Row, key: string): void {
        const file = (event.target as HTMLInputElement).files?.[0];
        if (!file) return;
        this.uploading = true;
        this.upload.upload(file).subscribe({
            next: (res) => {
                this.uploading = false;
                if (res.success && res.data) row[key] = res.data.url;
                else this.message.add({ severity: 'error', summary: 'Error', detail: 'Upload failed.' });
            },
            error: () => {
                this.uploading = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: 'Upload failed.' });
            }
        });
    }

    save(): void {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        this.saving = true;
        const values = this.form.getRawValue() as Row;
        // empty text -> null so the website falls back to its built-in text
        for (const f of this.cfg.fields) if ((f.type === 'text' || f.type === 'textarea' || f.type === 'richtext' || f.type === 'image' || f.type === 'select') && values[f.key] === '') values[f.key] = null;
        // list fields travel as JSON text; rows without any value are dropped
        for (const f of this.cfg.fields) {
            if (f.type !== 'list') continue;
            const rows = (this.lists[f.key] ?? []).filter((r) => Object.values(r).some((v) => v !== undefined && v !== null && String(v).trim() !== ''));
            values[f.key] = rows.length ? JSON.stringify(rows) : null;
        }
        // the backend replaces every editable column of a record, so an edit sends the whole record
        const body: Row = this.editing ? { ...this.editing, ...values } : values;
        delete body['_depth'];
        const request = this.editing ? this.http.patch<ApiResponse<unknown>>(this.url(), body) : this.http.put<ApiResponse<unknown>>(this.url(), body);
        request.subscribe({
            next: (res) => {
                this.saving = false;
                if (res.success) {
                    this.dialog = false;
                    this.form.markAsPristine();
                    this.message.add({ severity: 'success', summary: 'Saved', detail: `The ${this.cfg.singular} was saved.` });
                    this.load();
                } else {
                    this.message.add({ severity: 'error', summary: 'Not saved', detail: res.message ?? 'Please check the form.' });
                }
            },
            error: (e) => {
                this.saving = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: e?.status === 403 ? "You don't have permission to do this." : 'Save failed.' });
            }
        });
    }

    remove(row: Row): void {
        this.confirmation.confirm({
            message: `Delete this ${this.cfg.singular}?`,
            header: 'Confirm delete',
            icon: 'pi pi-exclamation-triangle',
            accept: () =>
                this.http.delete<ApiResponse<unknown>>(this.url(String(row['id']))).subscribe({
                    next: (res) => {
                        if (res.success) {
                            this.message.add({ severity: 'success', summary: 'Deleted', detail: `The ${this.cfg.singular} was deleted.` });
                            this.load();
                        } else this.message.add({ severity: 'error', summary: 'Error', detail: res.message ?? 'Delete failed.' });
                    },
                    error: () => this.message.add({ severity: 'error', summary: 'Error', detail: 'Delete failed.' })
                })
        });
    }

    onFile(event: Event, key: string): void {
        const file = (event.target as HTMLInputElement).files?.[0];
        if (!file) return;
        this.uploading = true;
        this.upload.upload(file).subscribe({
            next: (res) => {
                this.uploading = false;
                if (res.success && res.data) this.form.patchValue({ [key]: res.data.url });
                else this.message.add({ severity: 'error', summary: 'Error', detail: 'Upload failed.' });
            },
            error: () => {
                this.uploading = false;
                this.message.add({ severity: 'error', summary: 'Error', detail: 'Upload failed.' });
            }
        });
    }

    /** Absolute links (content imported from the old site) are used as they are; uploaded files live under /uploads. */
    img(path?: string | null): string {
        if (!path) return '';
        return /^https?:/i.test(path) ? path : `${environment.mediaUrl}/${path.replace(/^\//, '')}`;
    }

    dateValue(key: string): string {
        const ms = this.form.get(key)?.value as number | null;
        return ms ? new Date(ms).toISOString().slice(0, 10) : '';
    }

    setDate(key: string, event: Event): void {
        const v = (event.target as HTMLInputElement).value;
        this.form.patchValue({ [key]: v ? new Date(v + 'T23:59:59').getTime() : null });
    }

    dateText(ms?: number | null): string {
        return ms ? new Date(ms).toLocaleDateString() : '';
    }

    tagSeverity(value: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        const map: Record<string, 'success' | 'info' | 'warn' | 'danger'> = { hot: 'danger', urgent: 'warn', exclusive: 'info', upcoming: 'info', ongoing: 'warn', completed: 'success', New: 'danger', Contacted: 'warn', Closed: 'success' };
        return map[value] ?? 'secondary';
    }

    optionLabel(f: CmsField, value: unknown): string {
        return this.optionsOf(f).find((o) => o.value === value)?.label ?? (value == null ? '' : String(value));
    }

    invalid(key: string): boolean {
        const c = this.form.get(key);
        return !!c && c.invalid && c.touched;
    }

    colspan(): number {
        return this.cfg.columns.length + 1;
    }
}
