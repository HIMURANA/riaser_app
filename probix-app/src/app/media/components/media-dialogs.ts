import { DialogService, DynamicDialogRef } from 'primeng/dynamicdialog';
import { RequestDetail } from './request-detail/request-detail';
import { RequestForm } from './request-form/request-form';
import { PropertyInfo } from './property-info/property-info';

const dialogStyle = { width: '56rem', 'max-width': '95vw' };

/** Wide on desktop, nearly full width on tablets, edge to edge on phones. */
const dialogBreakpoints = { '960px': '95vw', '640px': '100vw' };

/** Opens the read-only request detail. */
export function openMediaDetail(dialogService: DialogService, id: number): DynamicDialogRef | null {
  return dialogService.open(RequestDetail, {
    header: 'Shoot request',
    data: { id },
    modal: true,
    closable: true,
    dismissableMask: true,
    style: dialogStyle,
    breakpoints: dialogBreakpoints
  });
}

/** Opens the property's basic info (type, size, address, price, building) for a request. */
export function openMediaPropertyInfo(dialogService: DialogService, productId: number, piCode?: string | null): DynamicDialogRef | null {
  return dialogService.open(PropertyInfo, {
    header: piCode ? `${piCode} · Property info` : 'Property info',
    data: { productId },
    modal: true,
    closable: true,
    dismissableMask: true,
    style: { width: '40rem', 'max-width': '95vw' },
    breakpoints: dialogBreakpoints
  });
}

/** Opens the create form, or the edit form when requestId is given. Closes with the saved request. */
export function openMediaRequestForm(dialogService: DialogService, requestId?: number, property?: { id: number; label?: string }, preferredDate?: number): DynamicDialogRef | null {
  return dialogService.open(RequestForm, {
    header: requestId ? 'Edit shoot request' : 'New shoot request',
    data: { requestId, productId: property?.id, productLabel: property?.label, preferredDate },
    modal: true,
    closable: true,
    style: { width: '44rem', 'max-width': '95vw' },
    breakpoints: dialogBreakpoints
  });
}
