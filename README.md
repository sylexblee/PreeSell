# Preesell – Authentication Implementation Brief

## Context
This repository contains the minimal relevant files required for completing the new Zitadel Login V2 + Blazor integration.
Preesell is a Blazor-based marketplace MVP.
Authentication is currently running via Zitadel Login V1.
Login V2 is enabled but not functioning correctly (verification, redirects, state handling).
Your task is NOT to build an identity system from scratch – most components already exist.

*Your job is to review, fix, complete, and extend the existing setup.*



### The repository includes:
- subset of Blazor auth logic
- Program.cs and csproj (auth config)
- Layouts and components using authentication state
- Pages requiring login (for redirect behavior)
- Caddy reverse proxy config
- Zitadel test-server docker config + secrets templates
- Shell-Install Script for Debian / Ubuntu Based Servers


## Prerequisites / existent Infrastructure / definitions

Most of the infrastructure already exists (approx. 90–95%). 

### Servers-Infrastructure:


All servers run:
Ubuntu 24.04.3 LTS (Noble)

- prod-app-01 → Caddy (native)  WAN+LAN interfaces + preesell.com App 
- test-idp-01 → Docker, Zitadel Test Instance, LAN only
- External DNS Provider, pointing to public IP-Address on prod-app WAN Interfacce, routed via caddy.
- Open Ports in Firewall sitting before prod-app are 443/80
- Path: Internet - Firewall - SRV PROD-APP-01 WAN-Caddy-LAN- SRV Test-App-01 ( Zitadel)
- Communication between prod-app-01 and test-idp-01 is unrestricted (no firewall), they communicate via internal LAN in the same subnet. 




### Zitadel is self-hosted and standalone on every system and follows the same system approach. 

PreeSell is running two separate Zitadel setups:

sso.preesell.com → TEST/Integration
 (the one with the failing V2 flow)

auth.preesell.com → PROD prototype ( follows TEST/Integration)
 (same issue with V2, but scope only is test only test/integration system sso.preesell.com). 

you can use preesell.com → MVP Prod system 
(press Anmelden on the top right corner) and then you will see the actual implemented registration flow, running on auth.preesell.com and can have a look by yourself.  

At the moment, registration is splitted between web app and zitadel ( zitadel/email / PW) - Blazor Web App, the rest of the userdata is stored in BlazorApp. 
Zitadel only is used for OIDC authentication on the preesell.com site. 


### Test/Integration Instance
Instance reachable via:
 https://sso.preesell.com/ui/v2/login/loginname
 https://sso.preesell.com/ui/v2/login/register

Console reachable via:
 https://sso.preesell.com/

*You will be invited after providing your email and assigned Org Owner role in the default Preesell organization.*
**SSH ACCESS also can get granted but on Test-Systems only**
The goal is to complete missing pieces in the Zitadel console:

### Login V2 configuration, metadata placeholders, project permissions, default user assignment.

Infrastructure References
Caddyfile:
 https://github.com/PreeSell-Support/preesell-auth-template/blob/main/infra/caddy/Caddyfile
Zitadel test server:
 https://github.com/PreeSell-Support/preesell-auth-template/tree/main/infra/zitadel-test
Docker Compose + reinstall scripts:
 https://github.com/PreeSell-Support/preesell-auth-template/tree/main/infra/zitadel-test/docker
Secrets templates:
 https://github.com/PreeSell-Support/preesell-auth-template/tree/main/infra/zitadel-test/secrets-templates
Blazor Auth Template Repo:
 https://github.com/PreeSell-Support/preesell-auth-template/tree/main/app


## PHASE 1 – Fix & Stabilize Zitadel Login V2 (Core Delivery)*
Goal
Make Zitadel Login V2 fully functional, stable, and correctly integrated behind Caddy.
Deliverables
Fix Login V2
Verification email triggers consistently


Resend flow works
- No “half logged in” state
- LoginName/Register pages behave correctly
- Clean redirect after registration & verification


Correct Zitadel Configuration
- Redirect URLs
- Callback URLs
- Post-logout URLs
- Trusted origins
- Hostname mapping for reverse proxy
- externalSecure logic validation


Reverse Proxy Validation (Caddy → Zitadel)
- Ensure correct headers
- Ensure correct secure cookie behavior
- Confirm no redirect loops or proxy mismatches
- Fix any CORS/redirect inconsistencies


Basic Metadata Validation
- Metadata read/write must work reliably
- User must be assigned the default role "private" on registration, unless business metadata is provided
- User must automatically be added to the project Preesell-Classifieds
- Default organization routing must function correctly (Full metadata implementation is part of Phase 2.)

### Expected Outcome (Phase 1)
Zitadel Login V2 is stable, reproducible, and production-ready in the dedicated test environment (no dependency on the main Preesell app).

# PHASE 2 – Authentication Architecture Completion (MVP Level)

## Goal
Implement metadata model, automatic role assignment, and provide a clean Blazor integration reference along with a minimal test setup for user creation and role assignment.

Deliverables

Metadata Model (MVP)

UserBasicTypes: private | business
BusinessType: basic | vat | agriculture

Private fields:
 nickname, username, displayName, gender, language (de/en), email

Business fields:
 businessName, vatId, websiteUrl, termsUrl, email, telephone, mobile

Clean JSON metadata structure
Fully reproducible across environments


### Roles
- private
- business-basic
- business-vat
- business-agriculture
- admin ( manually assigned in Zitadel)
- support  ( manually assigned in Zitadel)

###  Role Assignment via Actions V2
- Default role on signup: private
 
- After metadata is provided:
- If business/basic → assign business-basic, remove private
- If business/vat → assign business-vat, remove private
- If business/agriculture → assign business-agriculture, remove private


Delivered as:
- TypeScript Actions V2 script


##  Blazor / API Integration Kit (Minimal Test Setup)


### existent for Reference
Delivered in a separate folder/app:
Program.cs OIDC configuration
- Claims mapping example
- Example API payload for registration
- Basic Login/Logout UI reference

(No changes made directly to the main Preesell app — internal dev integrates the kit.)
Registration Flow (MVP Style)

Clean, unified registration flow communicating directly with Zitadel
Metadata populated during signup


Role assignment handled automatically via Actions V2


## Expected Outcome (Phase 2)

A complete, minimal, clean, and reproducible authentication architecture / app for testing that Preesell can integrate directly into the Blazor MVP.
Identity flow must reliably:
- Assign correct roles
- Handle metadata across all user types
- Expose claims cleanly to the Blazor client


# NEXT STEPS AFTER READING THIS

Review this document
- Provide a custom offer based on the described scope
- Raise any questions before placing the offer

After customer acceptance:
- Build Actions V2
- Build Registration Flow
- Build Blazor Integration Kit
- Provide full documentation and walkthrough if requested by the customer
- Review implementation with customer
- Final handover
