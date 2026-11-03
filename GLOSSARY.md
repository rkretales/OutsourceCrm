# Outsource Company CRM

Internal software for staff-augmentation companies: an outsourcing company uses it to win and keep clients, recruit and deploy staff to them, bill for that staff and handle client requests. Clients see their own slice of it through the portal.

## Organisations and people

**Company**:
An outsourcing business that uses the system. Every other record belongs to exactly one company, and no company can see another's data.
_Avoid_: Tenant (outside code comments about isolation), organisation, agency, firm

**Client**:
A business that buys staff from a company. A client starts as a prospect in the pipeline and becomes a client when its first deal is won.
_Avoid_: Customer, account, client company

**Contact**:
A person who works at a client, recorded by the company for communication. A contact may or may not have a portal user.
_Avoid_: Client user, stakeholder

**Internal user**:
Someone who works for the company and signs in to run it: sales, recruiters, account managers, finance, support.
_Avoid_: Employee, staff, agent, admin user

**Portal user**:
Someone who works at a client and signs in to the client portal. A portal user belongs to one company and one client, and never sees anything outside that client.
_Avoid_: Client user, customer user, external user

**Staff member**:
A person the company employs to work for clients. Staff members do not sign in.
_Avoid_: Employee, resource, worker, agent, seat

**Account manager**:
The internal user who owns a client relationship. Each client has exactly one.
_Avoid_: Owner, CSM, relationship manager

**Account team**:
The internal users assigned to a client, including its account manager.

## Access

**Permission**:
A single named capability, such as viewing invoices or approving a timesheet. Permissions are fixed by the product and cannot be created by a company.
_Avoid_: Right, privilege, claim, scope

**Role**:
A named bundle of permissions. Every company starts with the default roles and can create its own. Internal roles hold only internal permissions; portal roles hold only portal permissions.
_Avoid_: Group, profile, position

**Data scope**:
Whether a role's permissions reach all clients or only the clients on the user's account team.
_Avoid_: Visibility, record access

## Sales

**Deal**:
A potential piece of business with a client or prospect, worth a monthly amount. A deal is a new client, an expansion or a renewal.
_Avoid_: Opportunity, lead, prospect (for the deal itself)

**Prospect**:
A business with an open new-client deal that has not yet been won.
_Avoid_: Lead

**Expansion**:
A deal to add seats for an existing client.
_Avoid_: Upsell, add-on

**Monthly recurring revenue (MRR)**:
What a client is billed each month for its active deployments.
_Avoid_: ARR, run rate

## Contracts and billing

**Contract**:
The agreement between a company and a client, with a start date, an end date, payment terms and rate lines.
_Avoid_: Agreement, SOW, MSA

**Rate line**:
One role on a contract with its billing model and rate, valid from an effective date.
_Avoid_: Rate card item, price, SKU

**Rate card**:
All of a contract's rate lines together.

**Billing model**:
How a rate line is charged: per seat each month, or per approved hour.

**Seat**:
One billable place on a per-seat rate line, filled by one active deployment.
_Avoid_: Headcount (for a single place), position, slot

**Renewal**:
Extending a contract past its end date, automatically or through a renewal deal.

**Timesheet**:
One staff member's daily hours for one week on one deployment, sent to the client for approval.
_Avoid_: Time entry, log, DTR

**Deemed approval**:
Approval granted by the company's rules when a client has not acted on a submitted timesheet in time.
_Avoid_: Auto-approval

**Invoice**:
A monthly bill to a client for one contract, built from its seats, approved hours and any one-off charges.
_Avoid_: Bill, statement

**Invoice run**:
Producing draft invoices for every contract for one month.
_Avoid_: Billing cycle, batch

**Staff cost**:
What a staff member costs the company each month, used to work out margin.
_Avoid_: Salary, pay rate

**Gross margin**:
Invoiced revenue minus staff cost, for a client or the whole company over a period.
_Avoid_: Profit

## Recruitment and deployment

**Headcount request**:
A request to fill one or more positions for a client in a given role, by a target start date.
_Avoid_: Job order, requisition, vacancy

**Position**:
One place to fill within a headcount request.
_Avoid_: Opening, slot, seat

**Candidate**:
A person the company is considering for positions, who may apply to several headcount requests.
_Avoid_: Applicant, prospect

**Application**:
One candidate's progress through the recruitment stages for one headcount request.
_Avoid_: Submission, pipeline entry

**Submitted to client**:
The stage at which a client can see a candidate and approve or decline them.
_Avoid_: Shortlisted, endorsed

**Deployment**:
A staff member working for a client under a rate line, from a start date to an optional end date.
_Avoid_: Assignment, placement, allocation

**Bench**:
Staff members with no active deployment.
_Avoid_: Pool, unassigned

**Attrition**:
Deployments that ended because the staff member resigned or was terminated, measured against average headcount.
_Avoid_: Turnover, churn (churn is a client leaving)

**Replacement**:
A headcount request to replace a staff member whose deployment is ending, without changing the number of seats.

## Client requests

**Request**:
Something a client asks the company to do or answer, tracked against SLA targets.
_Avoid_: Ticket (in the product), case, issue

**Priority**:
How urgent a request is, from P1 (most urgent) to P4.

**SLA target**:
The time allowed for a request's first response and for its resolution, by priority.
_Avoid_: SLO, deadline

**First response**:
The first public reply to a request from an internal user.

**At risk**:
A request that has used 80% of an SLA target without meeting it.

**Breached**:
A request that has used more than 100% of an SLA target without meeting it.

## Relationships

- A **Company** has many **Clients**, **Internal users**, **Staff members** and **Roles**.
- A **Client** has one **Account manager**, an **Account team**, **Contacts**, **Portal users**, **Contracts**, **Deals** and **Requests**.
- A **Contract** has a **Rate card** of **Rate lines**; each **Deployment** bills against one **Rate line**.
- A won **Expansion** creates a **Headcount request**; a hired **Application** creates a **Deployment**.
- An **Invoice** covers one **Contract** for one month and draws on **Deployments** and approved **Timesheets**.

## Example dialogue

> **Account manager:** "Acme wants five more developers. I've logged an expansion and moved it to Won, so there's a headcount request for five positions on the Senior Developer rate line."
> **Recruiter:** "Two candidates are submitted to client. One is from the bench, so if Acme approves her we redeploy her rather than hire."
> **Finance:** "Bill her from the deployment start date. Her seat is prorated for the first month, and her timesheets don't matter because that rate line is per seat."
