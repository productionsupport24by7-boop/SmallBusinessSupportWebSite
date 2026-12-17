export interface IupdateTicketRequest {
  rowVersion: string;
  title?: string;
  description?: string;
  priority?: string;
  category?: string;
  status?: string;
  assignedToUserId?: number;
  resolutionDescription?: string | null;
}
