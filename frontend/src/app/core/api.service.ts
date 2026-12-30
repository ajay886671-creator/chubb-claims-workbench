import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  ClaimDetail,
  ClaimDocument,
  ClaimFilters,
  ClaimListItem,
  CreateClaimRequest,
  Dashboard,
  Lookups,
  PagedResult,
  RepairerMessage,
  UpdateClaimRequest,
} from './models';

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = '/api';

  getDashboard(): Observable<Dashboard> {
    return this.http.get<Dashboard>(`${this.base}/dashboard`);
  }

  getLookups(): Observable<Lookups> {
    return this.http.get<Lookups>(`${this.base}/lookups`);
  }

  getClaims(filters: ClaimFilters): Observable<PagedResult<ClaimListItem>> {
    let params = new HttpParams()
      .set('page', filters.page)
      .set('pageSize', filters.pageSize);
    if (filters.status) params = params.set('status', filters.status);
    if (filters.market) params = params.set('market', filters.market);
    if (filters.type) params = params.set('type', filters.type);
    if (filters.adjusterId) params = params.set('adjusterId', filters.adjusterId);
    if (filters.search) params = params.set('search', filters.search);
    return this.http.get<PagedResult<ClaimListItem>>(`${this.base}/claims`, { params });
  }

  getClaim(id: number): Observable<ClaimDetail> {
    return this.http.get<ClaimDetail>(`${this.base}/claims/${id}`);
  }

  createClaim(req: CreateClaimRequest): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims`, req);
  }

  updateClaim(id: number, req: UpdateClaimRequest): Observable<ClaimDetail> {
    return this.http.put<ClaimDetail>(`${this.base}/claims/${id}`, req);
  }

  changeStatus(id: number, targetStatus: string, note?: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${id}/status`, {
      targetStatus,
      note,
      actor: 'Claims Adjuster',
    });
  }

  addNote(id: number, note: string): Observable<ClaimDetail> {
    return this.http.post<ClaimDetail>(`${this.base}/claims/${id}/notes`, {
      note,
      actor: 'Claims Adjuster',
    });
  }

  uploadDocument(claimId: number, file: File, uploadedBy = 'Claims Adjuster'): Observable<ClaimDocument> {
    const form = new FormData();
    form.append('file', file);
    form.append('uploadedBy', uploadedBy);
    return this.http.post<ClaimDocument>(`${this.base}/claims/${claimId}/documents`, form);
  }

  getMessages(claimId: number): Observable<RepairerMessage[]> {
    return this.http.get<RepairerMessage[]>(`${this.base}/claims/${claimId}/messages`);
  }

  addMessage(
    claimId: number,
    body: string,
    repairerCompany?: string,
    direction: 'Inbound' | 'Outbound' = 'Outbound'
  ): Observable<RepairerMessage> {
    return this.http.post<RepairerMessage>(`${this.base}/claims/${claimId}/messages`, {
      body,
      authorName: 'Claims Adjuster',
      repairerCompany,
      direction,
    });
  }
}
