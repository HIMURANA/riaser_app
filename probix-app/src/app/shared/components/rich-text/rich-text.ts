import { Component, forwardRef, Input } from '@angular/core';
import { ControlValueAccessor, FormsModule, NG_VALUE_ACCESSOR } from '@angular/forms';
import { EditorModule } from 'primeng/editor';

/**
 * The one rich-text editor of the admin (form-control compatible: `<app-rich-text formControlName="content_en" />`).
 * Its toolbar offers only what the website can show and the server keeps when it cleans the text (headings, bold / italic, links,
 * lists, quotes), so staff never format something that silently disappears. The value is HTML; an empty editor gives ''.
 */
@Component({
    selector: 'app-rich-text',
    imports: [EditorModule, FormsModule],
    providers: [{ provide: NG_VALUE_ACCESSOR, useExisting: forwardRef(() => RichText), multi: true }],
    template: `
        <p-editor [ngModel]="value" (ngModelChange)="onInput($event)" [disabled]="disabled" [formats]="formats" [style]="{ height: height }" [placeholder]="placeholder">
            <ng-template #header>
                <span class="ql-formats">
                    <select class="ql-header" aria-label="Text style">
                        <option value="2">Heading</option>
                        <option value="3">Subheading</option>
                        <option selected>Normal text</option>
                    </select>
                </span>
                <span class="ql-formats">
                    <button type="button" class="ql-bold" aria-label="Bold"></button>
                    <button type="button" class="ql-italic" aria-label="Italic"></button>
                    <button type="button" class="ql-link" aria-label="Link"></button>
                </span>
                <span class="ql-formats">
                    <button type="button" class="ql-list" value="bullet" aria-label="Bullet list"></button>
                    <button type="button" class="ql-list" value="ordered" aria-label="Numbered list"></button>
                    <button type="button" class="ql-blockquote" aria-label="Quote"></button>
                    <button type="button" class="ql-clean" aria-label="Clear formatting"></button>
                </span>
            </ng-template>
        </p-editor>
    `
})
export class RichText implements ControlValueAccessor {
    @Input() height = '16rem';
    @Input() placeholder = '';

    readonly formats = ['header', 'bold', 'italic', 'link', 'list', 'blockquote'];
    value = '';
    disabled = false;

    private onChange: (v: string) => void = () => undefined;
    private onTouched: () => void = () => undefined;

    writeValue(v: string | null): void {
        this.value = v ?? '';
    }
    registerOnChange(fn: (v: string) => void): void {
        this.onChange = fn;
    }
    registerOnTouched(fn: () => void): void {
        this.onTouched = fn;
    }
    setDisabledState(d: boolean): void {
        this.disabled = d;
    }

    onInput(html: string | null): void {
        // Quill leaves "<p><br></p>" in an emptied editor
        const clean = !html || html.replace(/<p><br><\/p>/g, '').trim() === '' ? '' : html;
        this.value = clean;
        this.onChange(clean);
        this.onTouched();
    }
}
