import { Component, OnInit, computed, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../core/api.service';
import {
  Adjuster,
  ClaimDetail,
  ClaimPriority,
  ClaimStatus,
  Lookups,
  MessageDirection,
} from '../../core/models';

@Component({
  selector: 'app-claim-detail',
  imports: [FormsModule, RouterLink],
  templateUrl: './claim-detail.html',
  styleUrl: './claim-detail.css',
})
export class ClaimDetailComponent implements OnInit {
  private readonly api = inject(ApiService);

  readonly id = input.required<number>();

  readonly claim = signal<ClaimDetail | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly notice = signal<string | null>(null);
  readonly actionError = signal<string | null>(null);

  activeTab = signal<'overview' | 'documents' | 'messages' | 'timeline'>('overview');
  selectedStatus: ClaimStatus | '' = '';
  statusNote = '';
  noteText = '';
  messageText = '';
  messageDirection: MessageDirection = 'Outbound';
  repairerCompany = '';
  uploading = signal(false);

  // inline edit state
  editReserve: number | null = null;
  editApproved: number | null = null;
  editPriority: string = '';
  editAdjusterId: number | null = null;

  readonly isTerminal = computed(() => {
    const c = this.claim();
    return c ? c.allowedNextStatuses.length === 0 : false;
  });

  readonly marketLabels: Record<string, string> = {
    UnitedKingdom: 'United Kingdom',
    UnitedStates: 'United States',
    Canada: 'Canada',
    Australia: 'Australia',
    Germany: 'Germany',
    Singapore: 'Singapore',
  };

  readonly lookups = signal<Lookups | null>(null);

  ngOnInit(): void {
    this.load();
    this.api.getLookups().subscribe((l) => this.lookups.set(l));
  }

  adjustersForSelect(): Adjuster[] {
    return this.lookups()?.adjusters ?? [];
  }

  priorities(): ClaimPriority[] {
    return this.lookups()?.priorities ?? [];
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.api.getClaim(this.id()).subscribe({
      next: (c) => {
        this.claim.set(c);
        this.loading.set(false);
        this.syncEditFields(c);
      },
      error: () => {
        this.error.set('Failed to load claim.');
        this.loading.set(false);
      },
    });
  }

  private syncEditFields(c: ClaimDetail): void {
    this.editReserve = c.reserveAmount;
    this.editApproved = c.approvedAmount;
    this.editPriority = c.priority;
    this.editAdjusterId = c.adjuster.id;
    this.selectedStatus = '';
  }

  money(value: number | null | undefined): string {
    const c = this.claim();
    if (value === null || value === undefined) return '—';
    return new Intl.NumberFormat('en-GB', {
      style: 'currency',
      currency: c?.currency ?? 'GBP',
      maximumFractionDigits: 0,
    }).format(value);
  }

  date(value: string | null | undefined): string {
    if (!value) return '—';
    return new Date(value).toLocaleDateString('en-GB', {
      day: 'numeric',
      month: 'short',
      year: 'numeric',
    });
  }

  dateTime(value: string): string {
    return new Date(value).toLocaleString('en-GB', {
      day: 'numeric',
      month: 'short',
      hour: '2-digit',
      minute: '2-digit',
    });
  }

  fileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }

  submitStatusChange(): void {
    if (!this.selectedStatus) return;
    this.actionError.set(null);
    this.api.changeStatus(this.id(), this.selectedStatus, this.statusNote || undefined).subscribe({
      next: (c) => {
        this.claim.set(c);
        this.syncEditFields(c);
        this.statusNote = '';
        this.notice.set(`Status updated to ${c.status}.`);
      },
      error: (e) => this.actionError.set(e?.error?.error ?? 'Status transition rejected.'),
    });
  }

  submitNote(): void {
    if (!this.noteText.trim()) return;
    this.api.addNote(this.id(), this.noteText.trim()).subscribe({
      next: (c) => {
        this.claim.set(c);
        this.noteText = '';
        this.notice.set('Note added to timeline.');
      },
      error: (e) => this.actionError.set(e?.error?.error ?? 'Could not add note.'),
    });
  }

  saveFinancials(): void {
    this.actionError.set(null);
    this.api
      .updateClaim(this.id(), {
        reserveAmount: this.editReserve,
        approvedAmount: this.editApproved,
        priority: this.editPriority as ClaimDetail['priority'],
        assignedAdjusterId: this.editAdjusterId ?? undefined,
      })
      .subscribe({
        next: (c) => {
          this.claim.set(c);
          this.notice.set('Claim updated.');
        },
        error: (e) => this.actionError.set(e?.error?.error ?? 'Update failed.'),
      });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    this.uploading.set(true);
    this.api.uploadDocument(this.id(), file).subscribe({
      next: () => {
        this.uploading.set(false);
        input.value = '';
        this.load();
        this.notice.set('Document uploaded.');
      },
      error: (e) => {
        this.uploading.set(false);
        this.actionError.set(e?.error?.error ?? 'Upload failed.');
      },
    });
  }

  submitMessage(): void {
    if (!this.messageText.trim()) return;
    this.api
      .addMessage(
        this.id(),
        this.messageText.trim(),
        this.repairerCompany || undefined,
        this.messageDirection
      )
      .subscribe({
        next: () => {
          this.messageText = '';
          this.load();
        },
        error: () => this.actionError.set('Could not send message.'),
      });
  }
}
