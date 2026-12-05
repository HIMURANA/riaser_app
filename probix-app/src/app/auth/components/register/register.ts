import { registerRequest } from '@/auth/auth.model';
import { AuthService } from '@/auth/services/auth.service';
import { ApiResponse } from '@/store/master/master.interface';
import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { AbstractControl, FormBuilder, FormGroup, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MessageService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { IconField } from 'primeng/iconfield';
import { InputIcon } from 'primeng/inputicon';
import { InputText } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { Password } from 'primeng/password';
import { timer } from 'rxjs';

@Component({
    selector: 'app-register',
    imports: [CommonModule, FormsModule, ReactiveFormsModule, IconField, InputIcon, Password, ButtonModule, RouterModule, InputText, CheckboxModule, MessageModule],
    templateUrl: './register.html',
    styleUrl: './register.scss'
})
export class Register {
    formSubmitted = false;
    isLoading = false;

    registerForm: FormGroup = new FormGroup({});

    nameControl!: AbstractControl;
    phoneControl!: AbstractControl;
    emailControl!: AbstractControl;
    passwordControl!: AbstractControl;

    constructor(
        private fb: FormBuilder,
        private messageService: MessageService,
        private authService: AuthService,
        private router: Router
    ) {
        this.registerForm = this.fb.group({
            name: [null, [Validators.required]],
            phone: [null, Validators.required],
            email: [null, [Validators.required, Validators.email]],
            password: [null, [Validators.required]]
        });

        this.assignControlReferences();
    }

    onSubmit() {
        this.formSubmitted = true;
        this.isLoading = true;

        if (this.registerForm.invalid) {
            timer(500).subscribe(() => {
                this.isLoading = false;
                return;
            });

            return;
        }

        const payload: registerRequest = this.registerForm.value;
        this.authService.register(payload).subscribe({
            next: (response: ApiResponse<any>) => {
                if (response.success) {
                    this.messageService.add({
                        severity: 'success',
                        summary: 'Added',
                        detail: 'Sign up successed!'
                    });

                    this.registerForm.reset();
                    this.router.navigate(['auth/login']);
                } else {
                    this.messageService.add({
                        severity: 'error',
                        summary: 'Error',
                        detail: response.data.message || 'Action failed.'
                    });
                }
                this.formSubmitted = false;
                this.isLoading = false;
            },
            error: (err: any) => {
                this.messageService.add({
                    severity: 'error',
                    summary: 'Error',
                    detail: err.error?.message || 'Something went wrong.'
                });
                this.formSubmitted = false;
                this.isLoading = false;
            }
        });
    }

    isInvalid(controlName: string) {
        const control = this.registerForm.get(controlName);
        return control?.invalid && (control.touched || this.formSubmitted);
    }

    /** Private method to dynamically assign AbstractControl references */
    private assignControlReferences(): void {
        Object.keys(this.registerForm.controls).forEach((key) => {
            (this as any)[`${key}Control`] = this.registerForm.get(key) as AbstractControl;
        });
    }
}
