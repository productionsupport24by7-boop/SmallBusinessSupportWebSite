import { Routes } from '@angular/router';

import { Contact } from './features/contact/contact';
import { Dashboard } from './features/admin/dashboard/dashboard';
import { LoginComponent } from './features/login/login';

import { roleGuard } from './core/guards/role.guard';
import { AccessDeniedComponent } from './pages/access-denied/access-denied';
import { TicketList } from './features/tickets/ticket-list/ticket-list';
import { CreateTicketComponent } from './features/tickets/create-ticket/create-ticket';

import { TicketDetailsComponent } from './features/tickets/ticket-details.component/ticket-details.component';

import { RegisterComponent } from './features/register/register';
import { ProfileComponent } from './features/profile/profile';
import { ChangePasswordComponent } from './features/change-password/change-password';
import { SitePageComponent } from './features/site-content/site-page/site-page';
import { AdminSiteContentComponent } from './features/site-content/admin-site-content/admin-site-content';
import { OrganizationListComponent } from './features/organizations/organization-list';
import { OrganizationDetailComponent } from './features/organizations/organization-detail';
import { AcceptInvitationComponent } from './features/organizations/accept-invitation';

export const routes: Routes = [
  {
    path: 'organizations',
    component: OrganizationListComponent,
    canActivate: [roleGuard(['PlatformAdmin', 'OrganizationAdmin', 'Admin'])],
  },
  {
    path: 'organizations/:id',
    component: OrganizationDetailComponent,
    canActivate: [roleGuard(['PlatformAdmin', 'OrganizationAdmin', 'Admin'])],
  },
  {
    path: 'accept-invitation',
    component: AcceptInvitationComponent,
  },
  {
    path: 'admin/site-content',
    component: AdminSiteContentComponent,
    canActivate: [roleGuard(['Admin', 'OrganizationAdmin', 'PlatformAdmin'])],
  },
  {
    path: 'admin/dashboard',
    component: Dashboard,
    canActivate: [
      roleGuard([
        'Admin',
        'PlatformAdmin',
        'OrganizationAdmin',
        'SupportLead',
        'SupportAgent',
        'Customer',
      ]),
    ],
    //  path:'admin/dashboard',
    // loadComponent:()=>import('./features/admin/dashboard/dashboard')
    //     .then(m=>m.Dashboard)
  },
  {
    path: '',
    component: SitePageComponent,
    data: { slug: 'home' },
  },
  {
    path: 'contact',
    component: Contact,
    // canActivate: [roleGuard(['Admin', 'SupportAgent', 'Customer'])],
    //canActivate: [authGuard]
  },
  {
    path: 'tickets/:id',
    component: TicketDetailsComponent,
    canActivate: [
      roleGuard(['Admin', 'OrganizationAdmin', 'SupportLead', 'SupportAgent', 'Customer']),
    ],
  },
  {
    path: 'tickets',
    component: TicketList,
    canActivate: [
      roleGuard(['Admin', 'OrganizationAdmin', 'SupportLead', 'SupportAgent', 'Customer']),
    ],
    //canActivate: [roleGuard(['Customer'])],
  },
  {
    path: 'customer/tickets/create',
    component: CreateTicketComponent,
    canActivate: [
      roleGuard(['Admin', 'OrganizationAdmin', 'SupportLead', 'SupportAgent', 'Customer']),
    ],
  },
  {
    path: 'profile',
    component: ProfileComponent,
    canActivate: [roleGuard(['Admin', 'SupportAgent', 'Customer'])],
  },

  {
    path: 'change-password',
    component: ChangePasswordComponent,
    canActivate: [roleGuard(['Admin', 'SupportAgent', 'Customer'])],
  },
  {
    path: 'SitePageComponent',
    redirectTo: '',
    pathMatch: 'full',
  },

  //   {
  //     path: 'contact',
  //     loadComponent: () =>
  //         import('./features/contact/contact')
  //             .then(m => m.Contact)
  // }
  {
    path: 'access-denied',
    component: AccessDeniedComponent,
  },

  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'about', component: SitePageComponent, data: { slug: 'about' } },
  { path: 'services', component: SitePageComponent, data: { slug: 'services' } },
  { path: ':slug', component: SitePageComponent },
  {
    path: '**',
    redirectTo: '',
  },
];
