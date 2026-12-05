import { inject, Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';

import { environment } from '@/environments/environment';
import { ApiResponse } from '@/store/master/master.interface';
import { AdCampaignStatus } from '@/media/models/media.model';
import { AdCampaignDetail, AdCampaignSave, MetaTargetingOption } from '@/media/models/campaign.model';

const API_BASE = environment.apiBaseUrl;

/** SEO ad campaigns. Reads use httpResource with these URL builders; writes return the refreshed campaign detail. */
@Injectable({ providedIn: 'root' })
export class AdCampaignService {
  private http = inject(HttpClient);

  url = (path = '') => `${API_BASE}/ad-campaign${path ? `/${path}` : ''}`;

  countsUrl = () => this.url('counts');

  listUrl(statuses: AdCampaignStatus[], search?: string, unlinked = false, delivery?: 'live' | 'attention' | 'paused'): string {
    const params = new URLSearchParams();
    if (delivery) params.set('delivery', delivery);
    if (unlinked) params.set('unlinked', 'true');
    if (statuses.length) params.set('statuses', statuses.join(','));
    if (search?.trim()) params.set('search', search.trim());
    const qs = params.toString();
    return this.url() + (qs ? `?${qs}` : '');
  }

  detailUrl = (id: number) => this.url(String(id));
  propertiesUrl = (search?: string) => this.url(`properties${search?.trim() ? `?search=${encodeURIComponent(search.trim())}` : ''}`);
  planningOptionsUrl = (search?: string) => this.url(`planning-options${search ? `?search=${encodeURIComponent(search)}` : ''}`);
  performanceUrl = (id: number) => this.url(`${id}/performance`);
  metaConfigUrl = () => this.url('meta/config');
  leadFormsUrl = () => this.url('meta/lead-forms');
  targetingUrl = (type: 'interest' | 'location', q: string) =>
    this.url(`meta/targeting?type=${type}&q=${encodeURIComponent(q)}`);

  searchTargeting(type: 'interest' | 'location', q: string) {
    return this.http.get<ApiResponse<MetaTargetingOption[]>>(this.targetingUrl(type, q));
  }

  create(body: AdCampaignSave) {
    return this.http.put<ApiResponse<AdCampaignDetail>>(this.url(), body);
  }

  update(id: number, body: AdCampaignSave) {
    return this.http.patch<ApiResponse<AdCampaignDetail>>(this.url(String(id)), body);
  }

  cancel(id: number) {
    return this.http.post<ApiResponse<AdCampaignDetail>>(this.url(`${id}/cancel`), {});
  }

  /** Links an imported Meta ad (importedId) to a plan. */
  linkAd(planId: number, importedId: number) {
    return this.http.post<ApiResponse<AdCampaignDetail>>(this.url(`${planId}/link-ad`), { id: importedId });
  }

  /** Attaches an imported Meta ad to any property. */
  assignProperty(id: number, productId: number) {
    return this.http.post<ApiResponse<AdCampaignDetail>>(this.url(`${id}/assign-property`), { id: productId });
  }

  /** Re-reads the whole Meta ad account now. */
  importAll() {
    return this.http.post<ApiResponse<{ synced: number }>>(this.url('import'), {});
  }

  sync(id: number) {
    return this.http.post<ApiResponse<AdCampaignDetail>>(this.url(`${id}/sync`), {});
  }
}
