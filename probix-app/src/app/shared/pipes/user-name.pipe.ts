import { UserRoles } from '@/auth/auth.model';
import { Pipe, PipeTransform } from '@angular/core';

@Pipe({
    name: 'userName',
    pure: true // good for performance
})
export class UserNamePipe implements PipeTransform {
    transform(users: UserRoles[], userId: number | null | undefined): string {
        if (!users || !userId) {
            return '';
        }

        const found = users.find((x) => x.user?.id === userId);
        return found?.user?.name ?? '';
    }
}
