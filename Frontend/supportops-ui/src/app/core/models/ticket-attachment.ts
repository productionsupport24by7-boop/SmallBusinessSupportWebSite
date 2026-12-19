export interface TicketAttachment {
  id: number;
  fileName: string;
  contentType: string;
  fileSize: number;
  visibility: 'Public' | 'Internal';
  uploadedByUserId: number;
  uploadedOn: string;
  scanStatus: 'Pending' | 'Scanning' | 'Clean' | 'Rejected';
}
