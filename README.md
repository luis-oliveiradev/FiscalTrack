# FiscalTrack

API de estudo em .NET 10 para monitorar integrações fiscais (NF-e/NFC-e), com uma SEFAZ simulada. Usa apenas dados fictícios.

## Funcionalidades
- Cadastro idempotente pela chave de acesso (409 se o valor for diferente)
- Processamento em segundo plano
- Status com histórico
- Reprocessamento de falhas técnicas (até 3 tentativas de envio)

## Tecnologias
ASP.NET Core, Entity Framework Core, SQLite e xUnit.

## Como rodar
Na pasta da solução:

    dotnet test
    dotnet run --project FiscalTrackAPI --launch-profile https

A API fica em https://localhost:7203.

## Endpoints
| Método | Rota | Descrição |
|---|---|---|
| POST | /documentos | Envia um documento |
| GET | /documentos?status=&pagina=&tamanho= | Lista documentos |
| GET | /documentos/{id} | Detalha com histórico |
| POST | /documentos/{id}/reprocessar | Reenfileira uma falha técnica |

## Organização
- `Domain`: regras de negócio
- `Infrastructure`: banco de dados e SEFAZ simulada
- `FiscalTrackAPI`: endpoints e worker
- `Tests`: testes das regras de domínio

## Limitações conhecidas e próximos passos
- Sem autenticação (próximo passo: JWT)
- Banco criado com `EnsureCreated`, sem migrations
- Worker pensado para uma única instância
- Os testes cobrem o domínio, mas ainda não os endpoints nem o worker
