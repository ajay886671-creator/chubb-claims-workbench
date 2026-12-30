export type ClaimType = 'Motor' | 'Property';
export type ClaimStatus =
  | 'Reported'
  | 'UnderReview'
  | 'Investigation'
  | 'EstimatePending'
  | 'Approved'
  | 'PaymentIssued'
  | 'Closed'
  | 'Rejected'
  | 'Withdrawn';
export type ClaimPriority = 'Low' | 'Medium' | 'High' | 'Urgent';
export type Market =
  | 'Mumbai'
  | 'Zurich'
  | 'London'
  | 'NewYork'
  | 'Dubai'
  | 'Singapore';
export type ClaimEventType = 'Created' | 'StatusChange' | 'Note' | 'AssignmentChange';
export type MessageDirection = 'Inbound' | 'Outbound';

export interface ClaimListItem {
  id: number;
  claimNumber: string;
  claimType: ClaimType;
  status: ClaimStatus;
  priority: ClaimPriority;
  market: Market;
  claimantName: string;
  policyNumber: string;
  claimAmount: number;
  reserveAmount: number | null;
  currency: string;
  lossDate: string;
  reportedDate: string;
  daysOpen: number;
  adjusterName: string;
}

export interface Claimant {
  id: number;
  fullName: string;
  email: string;
  phone: string | null;
  address: string | null;
  city: string | null;
  postalCode: string | null;
  country: string;
}

export interface Policy {
  id: number;
  policyNumber: string;
  policyType: ClaimType;
  market: Market;
  coverageLimit: number;
  premium: number;
  startDate: string;
  endDate: string;
}

export interface Adjuster {
  id: number;
  fullName: string;
  email: string;
  phone: string | null;
}

export interface ClaimEvent {
  id: number;
  type: ClaimEventType;
  description: string;
  actor: string;
  occurredAt: string;
}

export interface ClaimDocument {
  id: number;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  uploadedBy: string;
  uploadedAt: string;
  downloadUrl: string;
}

export interface RepairerMessage {
  id: number;
  direction: MessageDirection;
  authorName: string;
  repairerCompany: string | null;
  body: string;
  sentAt: string;
}

export interface ClaimDetail {
  id: number;
  claimNumber: string;
  claimType: ClaimType;
  status: ClaimStatus;
  allowedNextStatuses: ClaimStatus[];
  priority: ClaimPriority;
  description: string;
  lossDate: string;
  reportedDate: string;
  claimAmount: number;
  reserveAmount: number | null;
  approvedAmount: number | null;
  currency: string;
  market: Market;
  daysOpen: number;
  claimant: Claimant;
  policy: Policy;
  adjuster: Adjuster;
  events: ClaimEvent[];
  documents: ClaimDocument[];
  messages: RepairerMessage[];
  createdAt: string;
  updatedAt: string;
  closedAt: string | null;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface Dashboard {
  totalClaims: number;
  openClaims: number;
  closedClaims: number;
  outstandingLiability: number;
  totalClaimedAmount: number;
  totalApprovedAmount: number;
  baseCurrency: string;
  highPriorityOpen: number;
  averageDaysOpen: number;
  claimsByStatus: { status: ClaimStatus; count: number }[];
  claimsByMarket: { market: Market; count: number }[];
  claimsByType: { claimType: ClaimType; count: number }[];
}

export interface Lookups {
  markets: Market[];
  claimTypes: ClaimType[];
  claimStatuses: ClaimStatus[];
  allowedTransitions: Record<string, ClaimStatus[]>;
  priorities: ClaimPriority[];
  adjusters: Adjuster[];
  claimants: Claimant[];
  policies: Policy[];
}

export interface UpdateClaimRequest {
  description?: string;
  priority?: ClaimPriority;
  claimAmount?: number;
  reserveAmount?: number | null;
  approvedAmount?: number | null;
  assignedAdjusterId?: number;
  claimantId?: number;
  policyId?: number;
}

export interface ClaimFilters {
  status?: ClaimStatus;
  market?: Market;
  type?: ClaimType;
  adjusterId?: number;
  search?: string;
  page: number;
  pageSize: number;
}

export interface CreateClaimRequest {
  claimType: ClaimType;
  priority: ClaimPriority;
  description: string;
  lossDate: string;
  reportedDate?: string;
  claimAmount: number;
  reserveAmount?: number | null;
  currency: string;
  market: Market;
  assignedAdjusterId: number;
  claimant: {
    fullName: string;
    email: string;
    phone?: string;
    address?: string;
    city?: string;
    postalCode?: string;
    country: string;
  };
  policy: {
    policyNumber: string;
    policyType: ClaimType;
    market: Market;
    coverageLimit: number;
    premium: number;
    startDate: string;
    endDate: string;
  };
}
