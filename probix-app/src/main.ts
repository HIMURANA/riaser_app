import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app.config';
import { AppComponent } from './app.component';
import { environment } from '@/environments/environment';

// Demo build only: visitors can open the Punch In / On-my-way dialogs, which ask the browser for the location.
// Inside the embedded demo that prompt can never be answered (and a visitor's real location must not be used),
// so answer with a fixed fake point. Nothing is saved anyway - writes are blocked client- and server-side.
if (environment.demo) {
    const fakePosition = (): GeolocationPosition =>
        ({
            coords: { latitude: 23.8103, longitude: 90.4125, accuracy: 25, altitude: null, altitudeAccuracy: null, heading: null, speed: null, toJSON: () => ({}) },
            timestamp: Date.now(),
            toJSON: () => ({})
        }) as GeolocationPosition;

    Object.defineProperty(navigator, 'geolocation', {
        configurable: true,
        value: {
            getCurrentPosition: (ok: PositionCallback) => void setTimeout(() => ok(fakePosition()), 250),
            watchPosition: (ok: PositionCallback) => {
                setTimeout(() => ok(fakePosition()), 250);
                return 1;
            },
            clearWatch: () => undefined
        }
    });
}

bootstrapApplication(AppComponent, appConfig).catch((err) => console.error(err));
