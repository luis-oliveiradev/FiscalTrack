# FiscalTrack

### API de monitoramento e processamento de integrações fiscais com C# e .NET 10

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-14-239120?logo=csharp)](https://learn.microsoft.com/dotnet/csharp/)
[![ASP.NET Core](https://img.shields.io/badge/ASP.NET%20Core-10.0-512BD4?logo=dotnet)](https://learn.microsoft.com/aspnet/core/)
[![Entity Framework Core](https://img.shields.io/badge/Entity%20Framework%20Core-10.0-512BD4)](https://learn.microsoft.com/ef/core/)
[![SQLite](https://img.shields.io/badge/Database-SQLite-003B57?logo=sqlite)](https://www.sqlite.org/)
[![Tests](https://img.shields.io/badge/Tests-xUnit-512BD4)](https://xunit.net/)

O **FiscalTrack** é uma API REST desenvolvida em C# e .NET 10 para simular o recebimento, a validação, o processamento e o monitoramento de documentos fiscais eletrônicos (NF-e e NFC-e).

O projeto simula a comunicação com um serviço externo de autorização fiscal e implementa mecanismos de validação da chave de acesso, idempotência, controle de concorrência, processamento em segundo plano, histórico de status e reprocessamento de falhas técnicas.

O objetivo é demonstrar práticas de desenvolvimento Backend, organização de código, consistência de dados e tratamento de falhas em integrações entre sistemas.

> **Projeto demonstrativo:** utiliza dados fictícios e uma integração simulada. Não se conecta aos serviços oficiais da SEFAZ e não emite nem autoriza documentos fiscais reais.

---

## Sumário

- [Funcionalidades](#funcionalidades)
- [Tecnologias](#tecnologias)
- [Arquitetura](#arquitetura)
- [Fluxo de processamento](#fluxo-de-processamento)
- [Validação fiscal](#validação-fiscal)
- [Idempotência e concorrência](#idempotência-e-concorrência)
- [Status dos documentos](#status-dos-documentos)
- [API e endpoints](#api-e-endpoints)
- [Testes](#testes)
- [Como executar](#como-executar)
- [Limitações e próximos passos](#limitações-e-próximos-passos)

---

## Funcionalidades

### Validação de documentos fiscais

- Validação estrutural da chave de acesso, com 44 dígitos.
- Verificação dos modelos de documento aceitos: **55 (NF-e)** e **65 (NFC-e)**.
- Cálculo e validação do dígito verificador utilizando o algoritmo módulo 11.
- Validação dos dados recebidos e de regras de negócio, incluindo o valor total.

### Idempotência e integridade dos dados

- Identificação dos documentos pela chave de acesso.
- Prevenção de cadastros duplicados.
- Índice `UNIQUE` no banco de dados para reforçar a unicidade da chave.
- Tratamento de conflitos decorrentes de inserções concorrentes.
- Resposta HTTP `409 Conflict` quando a mesma chave é recebida com informações divergentes.
- Controle otimista de concorrência nas alterações de estado.

### Processamento em segundo plano

- Serviço hospedado com `BackgroundService`.
- Busca periódica de documentos pendentes.
- Processamento em lotes de até 10 documentos.
- Tratamento individual dos documentos para que uma falha não interrompa todo o lote.
- Registro do resultado e de falhas durante o processamento.

### Histórico e reprocessamento

- Controle dos estados dos documentos.
- Validação de transições de status.
- Registro do histórico de processamento.
- Diferenciação entre rejeição de negócio e falha técnica.
- Endpoint para solicitar o reprocessamento de documentos com falha técnica.
- Limite de até 3 tentativas de processamento, conforme as regras implementadas.

### Consultas

- Listagem de documentos.
- Filtro por status.
- Paginação com limites de página e tamanho.
- Consulta individual com histórico de processamento.
- Uso de `AsNoTracking()` nas consultas de leitura aplicáveis.

---

## Tecnologias

| Tecnologia | Utilização |
|---|---|
| C# 14 | Linguagem de programação |
| .NET 10 | Plataforma de desenvolvimento e execução |
| ASP.NET Core 10 | Construção da API REST |
| Entity Framework Core 10 | ORM e persistência |
| SQLite | Banco de dados relacional |
| xUnit | Testes automatizados |
| Postman | Testes manuais dos endpoints e validação das respostas |
| Git e GitHub | Controle de versão e hospedagem do código |

> A versão padrão da linguagem para o projeto é C# 14, considerando o alvo `net10.0` e a ausência de uma configuração explícita de `LangVersion` nos projetos.

---

## Arquitetura

A solução separa as responsabilidades em projetos distintos, mantendo as regras de domínio afastadas dos detalhes de infraestrutura e da camada HTTP.

```text
FiscalTrack/
├── FiscalTrack.Domain/
│   └── Entidades e regras de negócio
│
├── FiscalTrack.Infrastructure/
│   └── Persistência e integração simulada
│
├── FiscalTrackAPI/
│   ├── Controllers e endpoints
│   ├── Configurações e dependências
│   └── Background Worker
│
├── FiscalTrack.Tests/
│   └── Testes automatizados
│
└── FiscalTrack.slnx
```

### Responsabilidades

- **Domain:** contém as entidades, estados e regras de negócio relacionadas aos documentos fiscais.
- **Infrastructure:** implementa a persistência com Entity Framework Core e a integração fiscal simulada.
- **FiscalTrackAPI:** disponibiliza os endpoints REST, configura as dependências e hospeda o serviço de processamento em segundo plano.
- **FiscalTrack.Tests:** concentra os testes automatizados das regras de domínio.

---

## Fluxo de processamento

O recebimento do documento é separado do processamento externo simulado. Depois de validado e registrado, o documento fica disponível para o serviço em segundo plano.

```mermaid
flowchart TD
    A[Requisição POST /documentos] --> B[Validar dados e chave de acesso]
    B --> C{Documento válido?}
    C -->|Não| D[Retornar erro de validação]
    C -->|Sim| E[Verificar chave de acesso]
    E --> F{Já existe?}
    F -->|Mesma chave e mesmos dados| G[Resposta idempotente]
    F -->|Mesma chave e dados divergentes| H[HTTP 409 Conflict]
    F -->|Não| I[Persistir documento]
    I --> J[Status Recebido]
    J --> K[BackgroundService busca pendentes]
    K --> L[Status Processando]
    L --> M[Integração SEFAZ simulada]
    M --> N{Resultado}
    N -->|Autorizado| O[Status Autorizado]
    N -->|Rejeitado| P[Status Rejeitado]
    N -->|Falha técnica| Q[Status FalhaTecnica]
    Q --> R[Solicitar reprocessamento pela API]
    R --> J
    O --> S[Atualizar histórico]
    P --> S
    Q --> S
```

### Resultados da integração simulada

A implementação simulada representa três resultados possíveis:

- **Autorização:** o documento é processado com sucesso.
- **Rejeição:** o serviço simulado retorna uma rejeição relacionada ao documento.
- **Falha técnica:** ocorre uma falha operacional, como timeout.

A simulação utiliza probabilidades para produzir diferentes cenários de teste. Os resultados são aleatórios; portanto, não há garantia de que um documento específico permaneça em determinado estado.

O reprocessamento é solicitado pelo endpoint próprio e não deve ser confundido com uma repetição automática ilimitada do Worker.

---

## Validação fiscal

A chave de acesso é validada antes do cadastro. A validação contempla:

1. Estrutura com 44 dígitos.
2. Identificação do modelo fiscal aceito (55 ou 65).
3. Cálculo do dígito verificador pelo algoritmo módulo 11.
4. Comparação do dígito calculado com o informado na chave.

Essas validações verificam a estrutura da chave no contexto demonstrativo do projeto. Não substituem validações completas dos documentos fiscais nem a autorização por um serviço oficial.

---

## Idempotência e concorrência

A idempotência evita que o reenvio de uma mesma operação produza cadastros duplicados.

No FiscalTrack, a chave de acesso é utilizada como identificador único do documento. A aplicação faz uma verificação prévia e o banco também possui um índice `UNIQUE`, protegendo a integridade em situações nas quais duas requisições tentam inserir a mesma chave simultaneamente.

O projeto também utiliza controle otimista de concorrência com Entity Framework Core para identificar alterações conflitantes em registros.

Quando a mesma chave é recebida com dados divergentes, a API retorna `409 Conflict`.

---

## Status dos documentos

Os estados definidos no projeto são:

| Status | Significado |
|---|---|
| `Recebido` | Documento cadastrado e aguardando processamento |
| `Processando` | Worker iniciou o processamento |
| `Autorizado` | Documento autorizado pela integração simulada |
| `Rejeitado` | Documento rejeitado pela integração simulada |
| `FalhaTecnica` | Ocorreu uma falha técnica durante o processamento |

Fluxo comum:

```text
Recebido → Processando → Autorizado
                         Rejeitado
                         FalhaTecnica
```

Um documento em `FalhaTecnica` pode ser solicitado para reprocessamento, retornando ao fluxo de processamento, desde que ainda esteja dentro do limite de tentativas.

---

## API e endpoints

A API disponibiliza os seguintes endpoints:

| Método | Endpoint | Descrição |
|---|---|---|
| `POST` | `/documentos` | Recebe e registra um documento fiscal |
| `GET` | `/documentos` | Lista documentos com filtros e paginação |
| `GET` | `/documentos/{id}` | Consulta um documento pelo identificador GUID, incluindo histórico |
| `POST` | `/documentos/{id}/reprocessar` | Solicita o reprocessamento de uma falha técnica |

### Cadastrar documento

```http
POST /documentos
Content-Type: application/json
```

Corpo da requisição:

```json
{
  "chaveAcesso": "32261211222333000181550010000000011123456786",
  "valorTotal": 100.00
}
```

O exemplo utiliza uma chave de teste do projeto. Em caso de cadastro novo, a API retorna `201 Created`. Requisições idempotentes e conflitos seguem as respostas descritas na implementação.

### Listar documentos

```http
GET /documentos?status=Autorizado&pagina=1&tamanho=10
```

Parâmetros:

| Parâmetro | Obrigatório | Descrição |
|---|---|---|
| `status` | Não | Filtra pelo status do documento |
| `pagina` | Não | Número da página; padrão 1 |
| `tamanho` | Não | Quantidade de registros; padrão 20, limitado de 1 a 100 |

Valores de status aceitos:

```text
Recebido
Processando
Autorizado
Rejeitado
FalhaTecnica
```

### Consultar documento e histórico

```http
GET /documentos/{id}
```

O parâmetro `{id}` deve ser um GUID retornado no cadastro. Se o documento não existir, a API retorna `404 Not Found`.

### Solicitar reprocessamento

```http
POST /documentos/{id}/reprocessar
```

Respostas relevantes:

| Situação | HTTP |
|---|---:|
| Reprocessamento solicitado | `202 Accepted` |
| Documento inexistente | `404 Not Found` |
| Status não permite reprocessar | `409 Conflict` |
| Limite de tentativas atingido | `409 Conflict` |

---

## Testes

O projeto utiliza **xUnit** para testes automatizados das regras de domínio e **Postman** para testes manuais da API.

Os testes manuais podem validar:

- Cadastro de documentos.
- Validação da chave de acesso.
- Respostas HTTP e estrutura JSON.
- Comportamento idempotente.
- Conflitos de duplicidade.
- Listagem, filtros e paginação.
- Solicitações de reprocessamento.

A cobertura automatizada atual está concentrada nas regras de domínio. Testes automatizados específicos para os endpoints e para o Worker são melhorias planejadas.

---

## Como executar

### Pré-requisitos

- .NET 10 SDK.
- Git.
- IDE compatível com .NET, como Visual Studio, Rider ou Visual Studio Code.

### 1. Clonar o repositório

```bash
git clone https://github.com/luis-oliveiradev/FiscalTrack.git
```

### 2. Entrar na pasta do projeto

```bash
cd FiscalTrack
```

### 3. Conferir o SDK instalado

```bash
dotnet --version
```

O ambiente deve possuir um SDK compatível com .NET 10.

### 4. Restaurar as dependências

```bash
dotnet restore FiscalTrack.slnx
```

### 5. Executar os testes

```bash
dotnet test FiscalTrack.slnx
```

### 6. Executar a API via HTTP

```bash
dotnet run --project ./FiscalTrackAPI/FiscalTrackAPI.csproj --launch-profile http
```

Endereço configurado:

```text
http://localhost:5234
```

### Executar via HTTPS

```bash
dotnet run --project ./FiscalTrackAPI/FiscalTrackAPI.csproj --launch-profile https
```

Endereço configurado:

```text
https://localhost:7203
```

O perfil HTTPS pode exigir que o certificado de desenvolvimento do ASP.NET Core esteja confiável na máquina. Para desenvolvimento local, também é possível utilizar o perfil HTTP.

### Documento OpenAPI

Em ambiente de desenvolvimento, a especificação OpenAPI fica disponível em:

```text
http://localhost:5234/openapi/v1.json
```

O projeto expõe o documento OpenAPI em JSON. Não inclui, na configuração atual, uma interface Swagger UI.

---

## Limitações conhecidas e próximos passos

O FiscalTrack é um projeto demonstrativo em evolução. Entre as melhorias planejadas estão:

- Implementar autenticação e autorização, por exemplo, com JWT.
- Substituir `EnsureCreated` por migrations do Entity Framework Core.
- Ampliar os testes automatizados para endpoints e Background Worker.
- Evoluir o processamento para suportar múltiplas instâncias de forma segura.
- Aprimorar logs, monitoramento e observabilidade.

O Worker atual foi projetado para execução em uma única instância. Um cenário distribuído exigiria mecanismos adicionais de coordenação e aquisição segura dos documentos pendentes.

---

## Conhecimentos demonstrados

- Desenvolvimento Backend com C# e .NET 10.
- Construção de APIs REST com ASP.NET Core.
- Programação orientada a objetos.
- Entity Framework Core e bancos relacionais.
- Validação de dados e regras de negócio.
- Algoritmo módulo 11 aplicado ao dígito verificador.
- Processamento em segundo plano com `BackgroundService`.
- Idempotência e controle de concorrência.
- Tratamento de exceções e falhas técnicas.
- Testes automatizados com xUnit e testes manuais com Postman.
- Separação de responsabilidades e organização de código.

---

**Desenvolvido por Luis Enrique Oliveira**  
GitHub: [@luis-oliveiradev](https://github.com/luis-oliveiradev)  
Repositório: [FiscalTrack](https://github.com/luis-oliveiradev/FiscalTrack)
