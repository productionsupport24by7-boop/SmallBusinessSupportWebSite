export interface TicketNote {
  id: number;
  note: string;
  visibility: 'Public' | 'Internal';
  createdByUserId: number;
  createdByName: string;
  createdOn: string;
}
