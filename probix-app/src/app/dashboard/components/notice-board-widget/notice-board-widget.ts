import { MenuStore } from '@/store/user/menu.store';
import { AccessKeyEnum } from '@/core/models/permission.model';
import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { ToggleSwitchModule } from 'primeng/toggleswitch';
import { TableModule } from 'primeng/table';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { EditorModule } from 'primeng/editor';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';
import { InputTextModule } from 'primeng/inputtext';
import { NoticeService, NoticeItem } from '@/dashboard/services/notice.service';
import { UserRoleStore } from '@/store/user/user-role.store';

@Component({
    selector: 'app-notice-board-widget',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, DialogModule, TagModule, TooltipModule, ToggleSwitchModule, TableModule, SelectModule, DatePickerModule, EditorModule, MessageModule, ToastModule, InputTextModule],
    providers: [MessageService],
    template: `
        <p-toast />

        <div class="notice-board-card">
            <!-- Header -->
            <div class="header-bar">
                <div class="header-title-area">
                    <div class="icon-badge">
                        <i class="pi pi-bullhorn text-white text-xl"></i>
                    </div>
                    <div>
                        <div class="flex items-center gap-2">
                            <h3 class="title-text m-0">Company Notice Board</h3>
                            <span class="count-badge" *ngIf="activeNotices().length > 0"> {{ activeNotices().length }} Active </span>
                        </div>
                        <p class="subtitle-text m-0">Official HR announcements, updates, and news</p>
                    </div>
                </div>

                <!-- HR Action Buttons -->
                <div class="hr-actions" *ngIf="isAdminOrHR">
                    <p-button label="Manage Notices" icon="pi pi-cog" variant="outlined" severity="secondary" size="small" (onClick)="openManageModal()" />
                    <p-button label="Post Notice" icon="pi pi-plus" severity="success" size="small" (onClick)="openPostModal()" />
                </div>
            </div>

            <!-- Active Notices List / Cards -->
            <div class="notices-container" *ngIf="!isLoading(); else loadingState">
                <div *ngIf="activeNotices().length === 0" class="empty-state">
                    <i class="pi pi-check-circle empty-icon"></i>
                    <p class="m-0 font-medium text-surface-600 dark:text-surface-300">No active announcements at the moment. You're all caught up!</p>
                </div>

                <div class="notices-grid" *ngIf="activeNotices().length > 0">
                    <div *ngFor="let n of activeNotices()" class="notice-item-card" [ngClass]="getPriorityBorderClass(n.priority)" (click)="openDetailModal(n)">
                        <div class="card-top-row">
                            <div class="flex items-center gap-2 flex-wrap">
                                <span class="priority-badge" [ngClass]="getPriorityBadgeClass(n.priority)">
                                    <i [class]="getPriorityIcon(n.priority)"></i>
                                    {{ getPriorityLabel(n.priority) }}
                                </span>
                                <span *ngIf="n.isPinned" class="pinned-badge"> <i class="pi pi-thumbtack"></i> Pinned </span>
                            </div>
                            <span class="date-label">
                                {{ formatDate(n.createdAt) }}
                            </span>
                        </div>

                        <h4 class="notice-title">{{ n.title }}</h4>

                        <div class="notice-excerpt" [innerHTML]="stripHtml(n.content)"></div>

                        <div class="card-footer-row">
                            <div class="flex items-center gap-3">
                                <span *ngIf="n.attachmentUrl" class="attachment-pill">
                                    <i [class]="n.attachmentType === 'image' ? 'pi pi-image' : 'pi pi-paperclip'"></i>
                                    {{ n.attachmentType === 'image' ? 'IMG' : 'DOC' }}
                                </span>
                                <span class="expiry-pill">
                                    <i class="pi pi-clock"></i>
                                    {{ formatExpiry(n.activeTo) }}
                                </span>
                            </div>

                            <button class="read-more-btn" (click)="openDetailModal(n); $event.stopPropagation()">Read More <i class="pi pi-arrow-right"></i></button>
                        </div>
                    </div>
                </div>
            </div>

            <ng-template #loadingState>
                <div class="loading-state">
                    <i class="pi pi-spin pi-spinner text-2xl text-emerald-500"></i>
                    <span>Loading company notices...</span>
                </div>
            </ng-template>
        </div>

        <!-- Read More / Detailed Notice Modal -->
        <p-dialog [(visible)]="showDetailModal" [modal]="true" [header]="selectedNotice?.title || 'Notice Details'" [style]="{ width: '45rem', maxWidth: '95vw' }" [breakpoints]="{ '768px': '100vw' }" styleClass="notice-dialog" [dismissableMask]="true">
            <div *ngIf="selectedNotice" class="detail-container">
                <div class="detail-header-meta">
                    <div class="flex items-center gap-2">
                        <span class="priority-badge" [ngClass]="getPriorityBadgeClass(selectedNotice.priority)">
                            {{ getPriorityLabel(selectedNotice.priority) }}
                        </span>
                        <span *ngIf="selectedNotice.isPinned" class="pinned-badge"> <i class="pi pi-thumbtack"></i> Pinned </span>
                    </div>
                    <span class="text-sm text-surface-500">
                        Posted by <strong>{{ selectedNotice.authorName }}</strong> on {{ formatDateTime(selectedNotice.createdAt) }}
                    </span>
                </div>

                <div class="detail-content-html" [innerHTML]="selectedNotice.content"></div>

                <!-- Attachment View / Download -->
                <div *ngIf="selectedNotice.attachmentUrl" class="attachment-view-box">
                    <div class="attachment-label"><i class="pi pi-paperclip"></i> Attached File:</div>
                    <div *ngIf="selectedNotice.attachmentType === 'image'" class="image-preview-wrapper">
                        <img [src]="getAttachmentUrl(selectedNotice.attachmentUrl)" alt="Attachment Preview" class="preview-img" />
                    </div>
                    <div class="flex items-center justify-between mt-2 p-3 bg-surface-100 dark:bg-surface-800 rounded-lg">
                        <span class="font-medium truncate">{{ selectedNotice.attachmentName || 'Attachment' }}</span>
                        <a [href]="getAttachmentUrl(selectedNotice.attachmentUrl)" target="_blank" class="download-btn-link"> <i class="pi pi-download"></i> Open / Download </a>
                    </div>
                </div>

                <div class="detail-footer-info">
                    <span><i class="pi pi-eye"></i> Viewed {{ selectedNotice.viewCount }} times</span>
                    <span><i class="pi pi-clock"></i> {{ formatExpiry(selectedNotice.activeTo) }}</span>
                </div>
            </div>
            <ng-template pTemplate="footer">
                <p-button label="Close" icon="pi pi-times" (onClick)="showDetailModal = false" severity="secondary" />
            </ng-template>
        </p-dialog>

        <!-- Post / Edit Notice Modal (HR Only) -->
        <p-dialog [(visible)]="showPostModal" [modal]="true" [header]="isEditing ? 'Edit Notice' : 'Post New Notice'" [style]="{ width: '50rem', maxWidth: '95vw' }" [breakpoints]="{ '768px': '100vw' }" styleClass="notice-dialog">
            <div class="flex flex-col gap-4 py-2">
                <!-- Title -->
                <div class="field-item">
                    <label class="field-label" for="n-title">Title *</label>
                    <input pInputText id="n-title" [(ngModel)]="noticeForm.title" placeholder="Enter announcement title..." class="w-full" />
                </div>

                <!-- Priority & Schedule Row -->
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                    <div class="field-item">
                        <label class="field-label">Priority Level</label>
                        <p-select [options]="priorityOptions" [(ngModel)]="noticeForm.priority" optionLabel="label" optionValue="value" styleClass="w-full" />
                    </div>
                    <div class="field-item">
                        <label class="field-label">How Many Time Active (Schedule)</label>
                        <p-select [options]="schedulePresets" [(ngModel)]="selectedPreset" (onChange)="onPresetChange()" optionLabel="label" optionValue="value" styleClass="w-full" />
                    </div>
                </div>

                <!-- Custom Date Range (Only when Custom Preset is selected) -->
                <div *ngIf="selectedPreset === 'CUSTOM'" class="grid grid-cols-1 sm:grid-cols-2 gap-4 p-3 bg-surface-100 dark:bg-surface-800 rounded-lg">
                    <div class="field-item">
                        <label class="field-label">Active From (Optional)</label>
                        <p-datepicker [(ngModel)]="customFromDate" [showTime]="true" [hourFormat]="'24'" placeholder="Start date & time" styleClass="w-full" />
                    </div>
                    <div class="field-item">
                        <label class="field-label">Active Until (Optional)</label>
                        <p-datepicker [(ngModel)]="customToDate" [showTime]="true" [hourFormat]="'24'" placeholder="Expiry date & time" styleClass="w-full" />
                    </div>
                </div>

                <!-- Rich Text Editor -->
                <div class="field-item">
                    <label class="field-label">Announcement Content (Rich Text) *</label>
                    <p-editor [(ngModel)]="noticeForm.content" [style]="{ height: '180px' }" placeholder="Write details, formatting, lists..." />
                </div>

                <!-- File Attachment Upload & Pin Toggle -->
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 items-center">
                    <div class="field-item">
                        <label class="field-label">Attach File (Img / PDF / Doc up to 10MB)</label>
                        <div class="flex items-center gap-2">
                            <input #fileInput type="file" (change)="onFileSelect($event)" accept=".jpg,.jpeg,.png,.pdf,.doc,.docx" style="display: none" />
                            <p-button [label]="noticeForm.attachmentName || 'Choose File'" icon="pi pi-upload" variant="outlined" severity="secondary" size="small" (onClick)="fileInput.click()" />
                            <p-button *ngIf="noticeForm.attachmentUrl" icon="pi pi-times" severity="danger" variant="text" size="small" (onClick)="removeAttachment()" pTooltip="Remove file" />
                        </div>
                    </div>

                    <div class="field-item">
                        <label class="field-label">Pin Announcement</label>
                        <div class="flex items-center gap-2">
                            <p-toggleswitch [(ngModel)]="noticeForm.isPinned" />
                            <span class="text-sm font-medium">Pin to top of employee dashboard</span>
                        </div>
                    </div>
                </div>
            </div>

            <ng-template pTemplate="footer">
                <p-button label="Cancel" icon="pi pi-times" (onClick)="showPostModal = false" severity="secondary" variant="outlined" />
                <p-button [label]="isEditing ? 'Save Changes' : 'Publish Notice'" icon="pi pi-check" [loading]="isSaving()" (onClick)="saveNotice()" severity="success" />
            </ng-template>
        </p-dialog>

        <!-- Manage Notices Drawer / Modal (HR Only) -->
        <p-dialog [(visible)]="showManageModal" [modal]="true" header="Manage Company Notices" [style]="{ width: '65rem', maxWidth: '98vw' }" [breakpoints]="{ '768px': '100vw' }" styleClass="notice-dialog">
            <div class="manage-table-wrapper manage-desktop">
                <p-table [value]="allNotices()" [loading]="isManagingLoading()" [paginator]="true" [rows]="5" styleClass="p-datatable-sm">
                    <ng-template pTemplate="header">
                        <tr>
                            <th>Title</th>
                            <th>Priority</th>
                            <th>Active Schedule</th>
                            <th>Views</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                    </ng-template>
                    <ng-template pTemplate="body" let-item>
                        <tr>
                            <td>
                                <div class="font-medium text-surface-900 dark:text-surface-100 flex items-center gap-1">
                                    <span>{{ item.title }}</span>
                                    <i *ngIf="item.isPinned" class="pi pi-thumbtack text-amber-500 text-xs"></i>
                                </div>
                                <span class="text-xs text-surface-500">{{ formatDate(item.createdAt) }}</span>
                            </td>
                            <td>
                                <span class="priority-badge" [ngClass]="getPriorityBadgeClass(item.priority)">
                                    {{ getPriorityLabel(item.priority) }}
                                </span>
                            </td>
                            <td>
                                <span class="text-xs font-medium">{{ formatExpiry(item.activeTo) }}</span>
                            </td>
                            <td>
                                <span class="text-sm font-semibold">{{ item.viewCount }}</span>
                            </td>
                            <td>
                                <p-toggleswitch [ngModel]="item.isActive" (onChange)="toggleStatus(item)" />
                            </td>
                            <td>
                                <div class="flex items-center gap-1">
                                    <p-button icon="pi pi-pencil" size="small" variant="text" severity="info" (onClick)="editNotice(item)" pTooltip="Edit" />
                                    <p-button icon="pi pi-trash" size="small" variant="text" severity="danger" (onClick)="deleteNotice(item)" pTooltip="Delete" />
                                </div>
                            </td>
                        </tr>
                    </ng-template>
                    <ng-template pTemplate="emptymessage">
                        <tr>
                            <td colspan="6" class="text-center py-4 text-surface-500">No notices found. Click "+ Post Notice" to add one.</td>
                        </tr>
                    </ng-template>
                </p-table>
            </div>
            <!-- Mobile: card list (table is too wide for phones) -->
            <div class="manage-mobile">
                <div *ngIf="isManagingLoading()" class="manage-empty"><i class="pi pi-spin pi-spinner"></i> Loading...</div>
                <div *ngIf="!isManagingLoading() && allNotices().length === 0" class="manage-empty">No notices found. Tap "Post Notice" to add one.</div>
                <div *ngFor="let item of allNotices()" class="manage-card">
                    <div class="mc-top">
                        <span class="mc-title">{{ item.title }}<i *ngIf="item.isPinned" class="pi pi-thumbtack text-amber-500 text-xs ml-1"></i></span>
                        <span class="priority-badge" [ngClass]="getPriorityBadgeClass(item.priority)">{{ getPriorityLabel(item.priority) }}</span>
                    </div>
                    <div class="mc-meta">
                        <span><i class="pi pi-calendar"></i> {{ formatDate(item.createdAt) }}</span>
                        <span><i class="pi pi-clock"></i> {{ formatExpiry(item.activeTo) }}</span>
                        <span><i class="pi pi-eye"></i> {{ item.viewCount }}</span>
                    </div>
                    <div class="mc-actions">
                        <label class="mc-status">
                            <p-toggleswitch [ngModel]="item.isActive" (onChange)="toggleStatus(item)" />
                            <span>{{ item.isActive ? 'Active' : 'Inactive' }}</span>
                        </label>
                        <div class="flex items-center gap-1">
                            <p-button label="Edit" icon="pi pi-pencil" size="small" variant="outlined" severity="info" (onClick)="editNotice(item)" />
                            <p-button icon="pi pi-trash" size="small" variant="outlined" severity="danger" (onClick)="deleteNotice(item)" ariaLabel="Delete" />
                        </div>
                    </div>
                </div>
            </div>
            <ng-template pTemplate="footer">
                <p-button label="Close" icon="pi pi-times" (onClick)="showManageModal = false" severity="secondary" />
            </ng-template>
        </p-dialog>
    `,
    styles: [
        `
            .notice-board-card {
                background: linear-gradient(135deg, rgba(255, 255, 255, 0.95) 0%, rgba(249, 250, 251, 0.9) 100%);
                border: 1px solid rgba(229, 231, 235, 0.8);
                border-radius: 16px;
                padding: 1.25rem 1.5rem;
                box-shadow: 0 4px 20px -2px rgba(0, 0, 0, 0.05);
                transition: all 0.2s ease;
            }
            :host-context(.dark) .notice-board-card {
                background: linear-gradient(135deg, rgba(30, 41, 59, 0.95) 0%, rgba(15, 23, 42, 0.9) 100%);
                border-color: rgba(51, 65, 85, 0.6);
                box-shadow: 0 4px 20px -2px rgba(0, 0, 0, 0.3);
            }

            .header-bar {
                display: flex;
                flex-wrap: wrap;
                align-items: center;
                justify-content: space-between;
                gap: 1rem;
                padding-bottom: 1rem;
                border-bottom: 1px solid rgba(229, 231, 235, 0.6);
                margin-bottom: 1.25rem;
            }
            :host-context(.dark) .header-bar {
                border-color: rgba(51, 65, 85, 0.6);
            }

            .header-title-area {
                display: flex;
                align-items: center;
                gap: 0.9rem;
            }

            .icon-badge {
                width: 44px;
                height: 44px;
                border-radius: 12px;
                background: linear-gradient(135deg, #10b981 0%, #059669 100%);
                display: flex;
                align-items: center;
                justify-content: center;
                box-shadow: 0 4px 12px rgba(16, 185, 129, 0.25);
            }

            .title-text {
                font-size: 1.2rem;
                font-weight: 700;
                color: #1e293b;
            }
            :host-context(.dark) .title-text {
                color: #f8fafc;
            }

            .subtitle-text {
                font-size: 0.82rem;
                color: #64748b;
            }
            :host-context(.dark) .subtitle-text {
                color: #94a3b8;
            }

            .count-badge {
                background: #d1fae5;
                color: #065f46;
                font-size: 0.75rem;
                font-weight: 600;
                padding: 0.15rem 0.55rem;
                border-radius: 999px;
            }
            :host-context(.dark) .count-badge {
                background: rgba(16, 185, 129, 0.2);
                color: #6ee7b7;
            }

            .hr-actions {
                display: flex;
                align-items: center;
                gap: 0.5rem;
            }

            .empty-state {
                display: flex;
                align-items: center;
                justify-content: center;
                gap: 0.6rem;
                padding: 1.5rem 0;
                color: #64748b;
            }

            .empty-icon {
                font-size: 1.3rem;
                color: #10b981;
            }

            .notices-grid {
                display: grid;
                grid-template-columns: repeat(auto-fill, minmax(300px, 1fr));
                gap: 1rem;
            }

            .notice-item-card {
                background: rgba(255, 255, 255, 0.7);
                border: 1px solid rgba(229, 231, 235, 0.9);
                border-left-width: 4px;
                border-radius: 12px;
                padding: 1rem;
                cursor: pointer;
                display: flex;
                flex-direction: column;
                justify-content: space-between;
                gap: 0.65rem;
                transition: all 0.2s cubic-bezier(0.4, 0, 0.2, 1);
            }
            :host-context(.dark) .notice-item-card {
                background: rgba(30, 41, 59, 0.6);
                border-color: rgba(51, 65, 85, 0.8);
            }

            .notice-item-card:hover {
                transform: translateY(-2px);
                box-shadow: 0 8px 25px -4px rgba(0, 0, 0, 0.08);
                border-color: #10b981;
            }

            .priority-normal {
                border-left-color: #3b82f6;
            }
            .priority-important {
                border-left-color: #f59e0b;
            }
            .priority-urgent {
                border-left-color: #ef4444;
            }

            .card-top-row {
                display: flex;
                align-items: center;
                justify-content: space-between;
                gap: 0.5rem;
            }

            .priority-badge {
                display: inline-flex;
                align-items: center;
                gap: 0.35rem;
                font-size: 0.72rem;
                font-weight: 700;
                padding: 0.2rem 0.6rem;
                border-radius: 6px;
                text-transform: uppercase;
                letter-spacing: 0.025em;
            }
            .badge-normal {
                background: #eff6ff;
                color: #2563eb;
            }
            .badge-important {
                background: #fffbeb;
                color: #d97706;
            }
            .badge-urgent {
                background: #fef2f2;
                color: #dc2626;
                animation: pulse 2s infinite;
            }
            :host-context(.dark) .badge-normal {
                background: rgba(59, 130, 246, 0.18);
                color: #60a5fa;
            }
            :host-context(.dark) .badge-important {
                background: rgba(245, 158, 11, 0.18);
                color: #fbbf24;
            }
            :host-context(.dark) .badge-urgent {
                background: rgba(239, 68, 68, 0.2);
                color: #f87171;
            }

            .pinned-badge {
                display: inline-flex;
                align-items: center;
                gap: 0.25rem;
                font-size: 0.72rem;
                font-weight: 600;
                background: #fef3c7;
                color: #b45309;
                padding: 0.2rem 0.5rem;
                border-radius: 6px;
            }
            :host-context(.dark) .pinned-badge {
                background: rgba(245, 158, 11, 0.2);
                color: #fcd34d;
            }

            .date-label {
                font-size: 0.75rem;
                color: #64748b;
            }
            :host-context(.dark) .date-label {
                color: #94a3b8;
            }

            .notice-title {
                font-size: 1.05rem;
                font-weight: 700;
                color: #0f172a;
                margin: 0;
                line-height: 1.35;
            }
            :host-context(.dark) .notice-title {
                color: #f1f5f9;
            }

            .notice-excerpt {
                font-size: 0.85rem;
                color: #475569;
                line-height: 1.45;
                display: -webkit-box;
                -webkit-line-clamp: 2;
                -webkit-box-orient: vertical;
                overflow: hidden;
                text-overflow: ellipsis;
            }
            :host-context(.dark) .notice-excerpt {
                color: #cbd5e1;
            }

            .card-footer-row {
                display: flex;
                align-items: center;
                justify-content: space-between;
                padding-top: 0.5rem;
                border-top: 1px dashed rgba(203, 213, 225, 0.6);
                margin-top: 0.2rem;
            }
            :host-context(.dark) .card-footer-row {
                border-color: rgba(51, 65, 85, 0.6);
            }

            .attachment-pill,
            .expiry-pill {
                display: inline-flex;
                align-items: center;
                gap: 0.3rem;
                font-size: 0.75rem;
                font-weight: 500;
                color: #64748b;
            }
            :host-context(.dark) .attachment-pill,
            :host-context(.dark) .expiry-pill {
                color: #94a3b8;
            }
            .attachment-pill {
                color: #10b981;
                font-weight: 600;
            }

            .read-more-btn {
                background: transparent;
                border: none;
                color: #10b981;
                font-size: 0.8rem;
                font-weight: 600;
                display: inline-flex;
                align-items: center;
                gap: 0.3rem;
                cursor: pointer;
                padding: 0;
                transition: gap 0.2s ease;
            }
            .read-more-btn:hover {
                gap: 0.45rem;
                color: #059669;
            }

            .loading-state {
                display: flex;
                align-items: center;
                justify-content: center;
                gap: 0.75rem;
                padding: 2rem 0;
                color: #64748b;
                font-weight: 500;
            }

            /* Detail Modal */
            .detail-container {
                display: flex;
                flex-direction: column;
                gap: 1rem;
            }

            .detail-header-meta {
                display: flex;
                align-items: center;
                justify-content: space-between;
                flex-wrap: wrap;
                gap: 0.5rem;
                padding-bottom: 0.75rem;
                border-bottom: 1px solid rgba(229, 231, 235, 0.8);
            }
            :host-context(.dark) .detail-header-meta {
                border-color: rgba(51, 65, 85, 0.8);
            }

            .detail-content-html {
                font-size: 0.95rem;
                line-height: 1.6;
                color: #334155;
                min-height: 80px;
            }
            :host-context(.dark) .detail-content-html {
                color: #e2e8f0;
            }

            .attachment-view-box {
                border: 1px solid rgba(229, 231, 235, 0.8);
                border-radius: 10px;
                padding: 0.85rem;
                background: rgba(248, 250, 252, 0.8);
            }
            :host-context(.dark) .attachment-view-box {
                border-color: rgba(51, 65, 85, 0.8);
                background: rgba(15, 23, 42, 0.5);
            }

            .attachment-label {
                font-size: 0.82rem;
                font-weight: 600;
                color: #475569;
                margin-bottom: 0.5rem;
                display: flex;
                align-items: center;
                gap: 0.35rem;
            }
            :host-context(.dark) .attachment-label {
                color: #cbd5e1;
            }

            .image-preview-wrapper {
                max-height: 350px;
                overflow: hidden;
                border-radius: 8px;
                display: flex;
                align-items: center;
                justify-content: center;
                background: #000;
            }

            .preview-img {
                max-width: 100%;
                max-height: 350px;
                object-fit: contain;
            }

            .download-btn-link {
                display: inline-flex;
                align-items: center;
                gap: 0.4rem;
                font-size: 0.85rem;
                font-weight: 600;
                color: #10b981;
                text-decoration: none;
                padding: 0.4rem 0.8rem;
                border-radius: 6px;
                background: rgba(16, 185, 129, 0.1);
                transition: all 0.15s ease;
            }
            .download-btn-link:hover {
                background: rgba(16, 185, 129, 0.2);
            }

            .detail-footer-info {
                display: flex;
                align-items: center;
                justify-content: space-between;
                font-size: 0.78rem;
                color: #64748b;
                padding-top: 0.75rem;
                border-top: 1px solid rgba(229, 231, 235, 0.8);
            }
            :host-context(.dark) .detail-footer-info {
                border-color: rgba(51, 65, 85, 0.8);
                color: #94a3b8;
            }

            .field-item {
                display: flex;
                flex-direction: column;
                gap: 0.4rem;
            }

            .field-label {
                font-size: 0.84rem;
                font-weight: 600;
                color: #334155;
            }
            :host-context(.dark) .field-label {
                color: #cbd5e1;
            }

            @keyframes pulse {
                0%,
                100% {
                    opacity: 1;
                }
                50% {
                    opacity: 0.75;
                }
            }

            .manage-mobile { display: none; }

            @media (max-width: 768px) {
                .notice-board-card { padding: 1rem; }
                .header-bar { flex-direction: column; align-items: stretch; gap: 0.75rem; }
                .title-text { font-size: 1.05rem; }
                .hr-actions { display: grid; grid-template-columns: 1fr 1fr; gap: 0.5rem; }
                .hr-actions ::ng-deep .p-button { width: 100%; justify-content: center; }

                .manage-desktop { display: none; }
                .manage-mobile { display: flex; flex-direction: column; gap: 0.75rem; }
                .manage-empty { text-align: center; padding: 1.5rem 0.5rem; color: #64748b; font-size: 0.9rem; }
                .manage-card {
                    border: 1px solid rgba(148, 163, 184, 0.3);
                    border-radius: 12px;
                    padding: 0.875rem;
                    background: var(--surface-card, #fff);
                    display: flex;
                    flex-direction: column;
                    gap: 0.625rem;
                }
                .mc-top { display: flex; justify-content: space-between; align-items: flex-start; gap: 0.5rem; }
                .mc-title { font-weight: 700; font-size: 0.95rem; line-height: 1.3; word-break: break-word; }
                .mc-meta { display: flex; flex-wrap: wrap; gap: 0.375rem 0.875rem; font-size: 0.75rem; color: #64748b; }
                .mc-meta i { font-size: 0.7rem; margin-right: 0.2rem; }
                .mc-actions { display: flex; justify-content: space-between; align-items: center; gap: 0.5rem; padding-top: 0.625rem; border-top: 1px solid rgba(148, 163, 184, 0.25); }
                .mc-status { display: flex; align-items: center; gap: 0.5rem; font-size: 0.8rem; font-weight: 600; }
            }
        `
    ]
})
export class NoticeBoardWidget implements OnInit {
    private readonly menuStore = inject(MenuStore);
    private noticeService = inject(NoticeService);
    private userRoleStore = inject(UserRoleStore);
    private messageService = inject(MessageService);

    activeNotices = signal<NoticeItem[]>([]);
    allNotices = signal<NoticeItem[]>([]);
    isLoading = signal<boolean>(true);
    isManagingLoading = signal<boolean>(false);
    isSaving = signal<boolean>(false);

    showDetailModal = false;
    showPostModal = false;
    showManageModal = false;
    isEditing = false;

    selectedNotice: NoticeItem | null = null;
    editingId: number | null = null;

    noticeForm: Partial<NoticeItem> = {
        title: '',
        content: '',
        priority: 0,
        isActive: true,
        isPinned: false
    };

    selectedPreset: string = 'WEEK';
    customFromDate: Date | null = null;
    customToDate: Date | null = null;

    priorityOptions = [
        { label: 'Normal (Info)', value: 0 },
        { label: 'Important (Warning)', value: 1 },
        { label: 'Urgent (Critical)', value: 2 }
    ];

    schedulePresets = [
        { label: '24 Hours', value: '24H' },
        { label: '3 Days', value: '3D' },
        { label: '1 Week', value: 'WEEK' },
        { label: '1 Month', value: 'MONTH' },
        { label: 'Always Active (No Expiration)', value: 'ALWAYS' },
        { label: 'Custom Date Range', value: 'CUSTOM' }
    ];

    get isAdminOrHR(): boolean {
        const user = this.userRoleStore.user();
        if (user?.isSuper) return true;
        const roles = this.userRoleStore.roles();
        return this.menuStore.hasPermission(AccessKeyEnum.HrNoticeManage);
    }

    ngOnInit() {
        this.loadActiveNotices();
    }

    loadActiveNotices() {
        this.isLoading.set(true);
        this.noticeService.getActiveNotices().subscribe({
            next: (res) => {
                this.isLoading.set(false);
                if (res.success) {
                    this.activeNotices.set(res.data || []);
                }
            },
            error: () => {
                this.isLoading.set(false);
            }
        });
    }

    loadAllNotices() {
        this.isManagingLoading.set(true);
        this.noticeService.getAllNotices().subscribe({
            next: (res) => {
                this.isManagingLoading.set(false);
                if (res.success) {
                    this.allNotices.set(res.data || []);
                }
            },
            error: () => {
                this.isManagingLoading.set(false);
            }
        });
    }

    openDetailModal(notice: NoticeItem) {
        this.selectedNotice = { ...notice };
        this.showDetailModal = true;
        // Call API to increment ViewCount
        this.noticeService.getNoticeById(notice.id).subscribe({
            next: (res) => {
                if (res.success && this.selectedNotice && this.selectedNotice.id === notice.id) {
                    this.selectedNotice.viewCount = res.data.viewCount;
                    // Update activeNotices view count locally
                    this.activeNotices.update((list) => list.map((n) => (n.id === notice.id ? { ...n, viewCount: res.data.viewCount } : n)));
                }
            }
        });
    }

    openPostModal() {
        this.isEditing = false;
        this.editingId = null;
        this.noticeForm = {
            title: '',
            content: '',
            priority: 0,
            isActive: true,
            isPinned: false
        };
        this.selectedPreset = 'WEEK';
        this.customFromDate = null;
        this.customToDate = null;
        this.showPostModal = true;
    }

    editNotice(notice: NoticeItem) {
        this.isEditing = true;
        this.editingId = notice.id;
        this.noticeForm = {
            title: notice.title,
            content: notice.content,
            priority: notice.priority,
            isActive: notice.isActive,
            isPinned: notice.isPinned,
            attachmentUrl: notice.attachmentUrl,
            attachmentName: notice.attachmentName,
            attachmentType: notice.attachmentType,
            activeFrom: notice.activeFrom,
            activeTo: notice.activeTo
        };

        if (!notice.activeTo && !notice.activeFrom) {
            this.selectedPreset = 'ALWAYS';
        } else {
            this.selectedPreset = 'CUSTOM';
            this.customFromDate = notice.activeFrom ? new Date(notice.activeFrom) : null;
            this.customToDate = notice.activeTo ? new Date(notice.activeTo) : null;
        }

        this.showPostModal = true;
    }

    openManageModal() {
        this.showManageModal = true;
        this.loadAllNotices();
    }

    onPresetChange() {
        const now = Date.now();
        switch (this.selectedPreset) {
            case '24H':
                this.noticeForm.activeFrom = now;
                this.noticeForm.activeTo = now + 86400000;
                break;
            case '3D':
                this.noticeForm.activeFrom = now;
                this.noticeForm.activeTo = now + 3 * 86400000;
                break;
            case 'WEEK':
                this.noticeForm.activeFrom = now;
                this.noticeForm.activeTo = now + 7 * 86400000;
                break;
            case 'MONTH':
                this.noticeForm.activeFrom = now;
                this.noticeForm.activeTo = now + 30 * 86400000;
                break;
            case 'ALWAYS':
                this.noticeForm.activeFrom = null;
                this.noticeForm.activeTo = null;
                break;
            case 'CUSTOM':
                // Will use DatePickers
                break;
        }
    }

    onFileSelect(event: any) {
        const file = event.target.files?.[0];
        if (!file) return;

        this.noticeService.uploadAttachment(file).subscribe({
            next: (res) => {
                if (res.success) {
                    this.noticeForm.attachmentUrl = res.data.url;
                    this.noticeForm.attachmentName = res.data.name;
                    this.noticeForm.attachmentType = res.data.type;
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Uploaded',
                        detail: 'Attachment uploaded successfully'
                    });
                }
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Upload Failed',
                    detail: err.error?.message || 'Could not upload file'
                });
            }
        });
    }

    removeAttachment() {
        this.noticeForm.attachmentUrl = null;
        this.noticeForm.attachmentName = null;
        this.noticeForm.attachmentType = null;
    }

    saveNotice() {
        if (!this.noticeForm.title?.trim() || !this.noticeForm.content?.trim()) {
            this.messageService.add({
                severity: 'warn',
                summary: 'Missing Fields',
                detail: 'Please provide a title and content for the announcement'
            });
            return;
        }

        if (this.selectedPreset === 'CUSTOM') {
            this.noticeForm.activeFrom = this.customFromDate ? this.customFromDate.getTime() : null;
            this.noticeForm.activeTo = this.customToDate ? this.customToDate.getTime() : null;
        } else if (this.selectedPreset !== 'CUSTOM' && !this.isEditing) {
            this.onPresetChange();
        }

        this.isSaving.set(true);

        const request$ = this.isEditing && this.editingId ? this.noticeService.updateNotice(this.editingId, this.noticeForm) : this.noticeService.createNotice(this.noticeForm);

        request$.subscribe({
            next: (res) => {
                this.isSaving.set(false);
                if (res.success) {
                    this.showPostModal = false;
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Success',
                        detail: this.isEditing ? 'Notice updated successfully' : 'Notice published successfully'
                    });
                    this.loadActiveNotices();
                    if (this.showManageModal) {
                        this.loadAllNotices();
                    }
                }
            },
            error: (err) => {
                this.isSaving.set(false);
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Could not save notice'
                });
            }
        });
    }

    toggleStatus(item: NoticeItem) {
        this.noticeService.toggleStatus(item.id).subscribe({
            next: (res) => {
                if (res.success) {
                    item.isActive = res.isActive;
                    this.messageService.add({
                        severity: 'info',
                        summary: 'Updated',
                        detail: res.message
                    });
                    this.loadActiveNotices();
                }
            }
        });
    }

    deleteNotice(item: NoticeItem) {
        this.noticeService.deleteNotice(item.id).subscribe({
            next: (res) => {
                if (res.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Deleted',
                        detail: 'Notice deleted successfully'
                    });
                    this.loadAllNotices();
                    this.loadActiveNotices();
                }
            }
        });
    }

    stripHtml(html?: string): string {
        if (!html) return '';
        const tmp = document.createElement('div');
        tmp.innerHTML = html;
        return tmp.textContent || tmp.innerText || '';
    }

    formatDate(timestamp: number): string {
        if (!timestamp) return '';
        const date = new Date(timestamp);
        return date.toLocaleDateString(undefined, { month: 'short', day: 'numeric', year: 'numeric' });
    }

    formatDateTime(timestamp: number): string {
        if (!timestamp) return '';
        const date = new Date(timestamp);
        return date.toLocaleDateString(undefined, {
            month: 'short',
            day: 'numeric',
            year: 'numeric',
            hour: '2-digit',
            minute: '2-digit'
        });
    }

    formatExpiry(activeTo?: number | null): string {
        if (!activeTo) return 'Always Active';
        const diff = activeTo - Date.now();
        if (diff <= 0) return 'Expired';
        const days = Math.floor(diff / (1000 * 60 * 60 * 24));
        const hours = Math.floor((diff % (1000 * 60 * 60 * 24)) / (1000 * 60 * 60));
        if (days > 0) return `Active for ${days}d ${hours}h`;
        if (hours > 0) return `Active for ${hours}h left`;
        return 'Expiring soon';
    }

    getPriorityBadgeClass(priority: number): string {
        switch (priority) {
            case 2:
                return 'badge-urgent';
            case 1:
                return 'badge-important';
            default:
                return 'badge-normal';
        }
    }

    getPriorityBorderClass(priority: number): string {
        switch (priority) {
            case 2:
                return 'priority-urgent';
            case 1:
                return 'priority-important';
            default:
                return 'priority-normal';
        }
    }

    getPriorityLabel(priority: number): string {
        switch (priority) {
            case 2:
                return 'Urgent';
            case 1:
                return 'Important';
            default:
                return 'Info';
        }
    }

    getPriorityIcon(priority: number): string {
        switch (priority) {
            case 2:
                return 'pi pi-exclamation-circle';
            case 1:
                return 'pi pi-exclamation-triangle';
            default:
                return 'pi pi-info-circle';
        }
    }

    getAttachmentUrl(path?: string | null): string {
        return this.noticeService.getAttachmentFullUrl(path);
    }
}
