export interface SitePageSection {
  id: number;
  heading: string;
  body: string;
  icon: string | null;
  features: string[];
  actionLabel: string | null;
  actionUrl: string | null;
  isPublished: boolean;
  sortOrder: number;
}

export interface SitePageSectionInput {
  heading: string;
  body: string;
  icon: string | null;
  features: string[];
  actionLabel: string | null;
  actionUrl: string | null;
  isPublished: boolean;
  sortOrder: number;
}

export interface SitePage {
  id: number;
  slug: string;
  title: string;
  subtitle: string;
  body: string;
  actionLabel: string | null;
  actionUrl: string | null;
  isPublished: boolean;
  sortOrder: number;
  createdOn: string;
  updatedOn: string;
  sections: SitePageSection[];
}

export interface SitePageInput {
  slug: string;
  title: string;
  subtitle: string;
  body: string;
  actionLabel: string | null;
  actionUrl: string | null;
  isPublished: boolean;
  sortOrder: number;
  sections: SitePageSectionInput[];
}
