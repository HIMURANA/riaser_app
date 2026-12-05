import { AssignRoleRequest, IRole, IUser, UserRoles } from '@/auth/auth.model';
import { AuthService } from '@/auth/services/auth.service';
import { environment } from '@/environments/environment';
import { OptionItem } from '@/product/models/product.model';
import { CommonService } from '@/shared/services/common.service';
import { MasterDataStore } from '@/store/master/master-data.store';
import { ApiResponse } from '@/store/master/master.interface';
import { CommonModule } from '@angular/common';
import { httpResource } from '@angular/common/http';
import { Component, effect, inject } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { MessageService } from 'primeng/api';
import { AvatarModule } from 'primeng/avatar';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { DynamicDialogConfig, DynamicDialogModule, DynamicDialogRef } from 'primeng/dynamicdialog';
import { InputGroupModule } from 'primeng/inputgroup';
import { InputGroupAddonModule } from 'primeng/inputgroupaddon';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SelectModule } from 'primeng/select';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TagModule } from 'primeng/tag';
import { tap } from 'rxjs';

const API_BASE = environment.apiBaseUrl;

@Component({
    selector: 'app-assign-role',
    imports: [
        FormsModule,
        ReactiveFormsModule,
        CommonModule,

        DynamicDialogModule,
        ButtonModule,
        SelectButtonModule,
        InputTextModule,
        TagModule,
        AvatarModule,
        CardModule,
        SelectModule,
        DialogModule,
        MessageModule,
        ButtonModule,
        InputGroupModule,
        InputGroupAddonModule
    ],
    templateUrl: './assign-role.html',
    styleUrl: './assign-role.scss'
})
export class AssignRole {
    apiUrl = (path: string) => `${API_BASE}/${path}`;
    masterDataStore = inject(MasterDataStore);

    visible = true;
    isLoading = false;

    roleAssignForm!: FormGroup;

    userIdControl!: AbstractControl;
    branchIdControl!: AbstractControl;
    roleIdControl!: AbstractControl;

    branches: OptionItem[] = [];
    roleOptions: OptionItem[] = [];

    user: IUser;

    get fullImgUrl(): string {
        if (this.user?.imgUrl) {
            return this.user.imgUrl.startsWith('http') ? this.user.imgUrl : `${API_BASE.replace('/api', '')}/uploads/${this.user.imgUrl}`;
        }
        return `https://ui-avatars.com/api/?name=${encodeURIComponent(this.user?.name ?? 'U')}&background=10b981&color=fff&bold=true&size=64`;
    }

    roles = httpResource<ApiResponse<IRole[]>>(() => {
        return this.apiUrl('role');
    });

    constructor(
        private messageService: MessageService,
        private commonService: CommonService,
        private fb: FormBuilder,
        private authService: AuthService,
        public ref: DynamicDialogRef,
        public config: DynamicDialogConfig
    ) {
        console.log('this.roles.value()?.data :', this.roles.value()?.data);
        this.user = this.config.data;
        console.log('this.config.data :', this.config.data);

        effect(() => {
            const res = this.roles.value(); // <-- signal read

            if (res?.data) {
                this.roleOptions = res.data.map((role) => ({
                    label: role.name!,
                    value: role.id.toString()
                }));
            }
        });
    }

    ngOnInit(): void {
        this.roleAssignForm = this.fb.group({
            userId: [this.config.data.id, Validators.required],
            branchId: [null, [Validators.required]],
            roleId: [null, [Validators.required]]
        });

        this.assignControlReferences();

        this.branches = this.masterDataStore.items().branches.map((branch) => ({ label: branch.name!, value: branch.id.toString() }));
    }

    onSave() {
        this.onSubmit();
        console.log('onSubmit :');
    }

    onCancel() {
        this.visible = false;
        this.ref?.close();
    }

    onSubmit() {
        console.log('this.roleAssignForm.invalid :', this.roleAssignForm);
        if (this.roleAssignForm.invalid) {
            this.roleAssignForm.markAllAsTouched();
            return;
        }

        this.isLoading = true;

        const payload: AssignRoleRequest = {
            user_id: this.userIdControl.value,
            branch_id: this.branchIdControl.value,
            role_id: this.roleIdControl.value
        };

        this.authService.assignRole(payload).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Role add successfully!'
                    });

                    this.roleAssignForm.reset();
                    this.ref?.close();
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data.message || 'Action failed.'
                    });
                }
                this.isLoading = false;
            },
            error: (err) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.isLoading = false;
            }
        });
    }

    isInvalid(controlName: string) {
        const control = this.roleAssignForm.get(controlName);
        return control?.invalid && control.touched;
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.roleAssignForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.roleAssignForm.get(key) as AbstractControl;
        });
    }
}
