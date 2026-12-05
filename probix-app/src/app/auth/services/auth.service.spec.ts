/// <reference types="jasmine" />

import { AuthService } from './auth.service';

describe('AuthService', () => {
    let service: AuthService;
    let storage: Record<string, string>;

    beforeEach(() => {
        storage = {};

        service = new AuthService(
            {} as any,
            {
                retrieve: (key: string) => storage[key] ?? null,
                store: (key: string, value: string) => {
                    storage[key] = value;
                },
                clear: (key: string) => {
                    delete storage[key];
                }
            } as any,
            {
                retrieve: (key: string) => storage[key] ?? null,
                store: (key: string, value: string) => {
                    storage[key] = value;
                },
                clear: (key: string) => {
                    delete storage[key];
                }
            } as any
        );
    });

    it('should resolve the current user id from the JWT payload', () => {
        const payload = btoa(JSON.stringify({ sub: 42 }));
        const token = `header.${payload}.signature`;

        storage['AUTH_TOKEN'] = token;

        expect(service.getCurrentUserId()).toBe(42);
    });
});
