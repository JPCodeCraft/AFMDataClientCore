# Shared library guidelines

The Photon decoder, packet models, upload handlers and PoW solver shared by the desktop (AlbionDataAvalonia) and Android (AFMDataClientMaui) clients. This repository is public, so keep server details and internal notes out of it.

- Run `dotnet format` on the source you changed.
- The Avalonia desktop Photon implementation is authoritative when the clients diverge. Keep decoder fixes centralized here.
- Add packet DTO constructors to `Protocol/Albion.Network/PacketFactory.cs`, including indirect subclasses. Do not use runtime reflection for packet construction.
- Register features explicitly. Shared handlers run before app adapters; subscribers must multicast and preserve packet order and response return codes.
- Keep UI, native capture, credentials, settings persistence and EF/database code in clients. Add no migrations here.
- Preserve wire JSON, endpoint paths, successful-upload deduplication, captured context, account isolation and the farming outbox format.
- Hosts own HTTP clients and logging configuration. Do not log credentials or enable verbose packet logging by default.
- Before you hand work over, run `dotnet build src/AFMDataClient.Core/AFMDataClient.Core.csproj -c Release` and `dotnet test tests/AFMDataClient.Core.Pow.Tests` once, build both clients against the change, and list the live-device checks still to do.
- The only test project covers PoW. Add a test when it protects something that could break without anyone noticing, such as packet decoding, an upload's wire format, the farming outbox or a bug you fixed. A few good cases beat many similar ones, and most small changes need none.
- Work on `beta` and push there; don't open pull requests (AFM merges and releases). Push a library commit before committing client submodule pins. CI must check out the pinned SHA recursively. Do not publish packages, app releases, or release tags without explicit instructions.
- Do not commit local caches, packet dumps, credentials, build output or personal application data. Preserve LICENSE and source attribution.
