# SMTP Forwarder

**Receive mail for unlimited domains on your own server and forward it through SendGrid.**

![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Blazor](https://img.shields.io/badge/Blazor-Server-512BD4) ![Azure Storage](https://img.shields.io/badge/Azure-Table%20%26%20Blob%20Storage-0078D4) ![License: MIT](https://img.shields.io/badge/license-MIT-green)

Point your domains' MX records at your server. SMTP Forwarder accepts their mail, screens it with SPF, DKIM, DMARC and Spamhaus, and forwards each message to the address you choose through the SendGrid API. A Blazor admin site lets you manage domains and forwarding rules, read the mail it received, and watch the logs.

![Inbox](docs/images/inbox.png)

📝 **Blog post:** [Deploy Your Own Unlimited Forwarding To SendGrid SMTP Server](https://blazorhelpwebsite.com/ViewBlogPost/20082)<br>
🔗 **Also see:** [BlazorSMTPServer](https://github.com/ADefWebserver/BlazorSMTPServer)

## Features

**Forwarding**
- **Unlimited domains** from a single server.
- **Forwarding rules** that send a specific address (`sales@example.com`) to any destination.
- **Catch-all forwarding** for every other address on a domain.
- **SendGrid delivery**, so you don't have to run an outbound mail relay.

**Protection**
- **SPF, DKIM and DMARC** checks on every incoming message.
- **Spamhaus** blocklist (RBL) lookups.
- Rejected messages are recorded in a searchable spam log.

**Admin site**
- **Inbox** with search, unread counts, a reading pane, attachments, reply and `.eml` download.
- **Mailbox list** in the sidebar, with an unread count for each address.
- **Service status**: the sidebar shows whether the SMTP service is running, based on a heartbeat it writes every 30 seconds.
- **Status panel** on Settings that shows which protections are on and whether each domain's MX record points at your server.
- **Server and spam logs** you can filter and export to CSV.
- Works on phones and tablets, and is protected by an app password.

**Storage**
- **Azure Table Storage** holds settings and logs.
- **Azure Blob Storage** keeps each received message as an `.eml` file (optional).

## Screenshots

| Settings and status | Domains and forwarding rules |
| :---: | :---: |
| ![Settings](docs/images/settings.png) | ![Domains](docs/images/domains.png) |
| **Server logs** | **On a phone** |
| ![Logs](docs/images/logs.png) | <img src="docs/images/mobile.png" alt="Inbox on a phone" width="260"> |

## Projects

| Project | What it does |
| --- | --- |
| `BlazorSMTPForwarderSrv` | The SMTP service. It listens on port 25, runs the anti-spam checks, saves messages and forwards them through SendGrid. |
| `BlazorSMTPForwarder.Web` | The Blazor Server admin site. |
| `BlazorSMTPForwarder.AppHost` | The Aspire host that runs both projects locally with the Azurite storage emulator. |
| `BlazorSMTPForwarder.ServiceDefaults` | Shared models and Aspire service defaults. |

## Run it locally

You need the .NET 10 SDK, the [Aspire CLI](https://learn.microsoft.com/dotnet/aspire/) and Docker (for Azurite).

```bash
aspire run
```

Open the admin site from the Aspire dashboard, then sign in with the `AppPassword` from `BlazorSMTPForwarder.Web/appsettings.json`. Under **Settings › Domains**, add the domains you want to receive mail for. The local SMTP service listens on port 25.

## How it works

```mermaid
sequenceDiagram
    participant Client as Sending mail server
    participant Zetian as SMTP service (Zetian)
    participant Handler as ZetianMessageHandler
    participant Table as Azure Table Storage
    participant Blob as Azure Blob Storage
    participant SendGrid as SendGrid API

    Note over Zetian, Table: Startup
    Zetian->>Table: Load settings (domains, rules, spam checks, SendGrid key)
    Zetian->>Table: Write heartbeat every 30 seconds

    Client->>Zetian: Connect and send email
    Note right of Zetian: Anti-spam: SPF, DKIM, DMARC, Spamhaus
    alt Fails the checks
        Zetian->>Table: Record in the spam log
        Zetian-->>Client: 550 Rejected as spam
    else Passes
        Zetian->>Handler: MessageReceived
        Handler->>Table: Reload settings
        opt Saving messages is on
            Handler->>Blob: Upload .eml file
        end
        loop Each recipient on a configured domain
            alt A forwarding rule matches
                Handler->>SendGrid: Forward to the rule's destination
            else Catch-all is set to Forward
                Handler->>SendGrid: Forward to the catch-all address
            end
            Handler->>Table: Log the result
        end
        Zetian-->>Client: 250 OK
    end
```

## License

[MIT](LICENSE.txt)
