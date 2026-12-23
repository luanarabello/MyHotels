# Relatório do Trabalho Prático — MyHotels

**Unidade Curricular:** Programação Web (2026/2027 — 1º Semestre)  
**Instituição:** Instituto Superior de Engenharia de Coimbra (ISEC/IPC)  
**Autores:** *(Preencher com Nome Completo, Nº de Aluno, Ramo e Curso)*  

---

## 1. Introdução e Objetivos

O presente trabalho prático tem como objetivo o desenvolvimento da plataforma **MyHotels**, uma prova de conceito para a gestão e reserva de alojamentos (quartos e apartamentos) de uma cadeia de hotéis e aparthoteis, implementada com base no ecossistema **.NET 8** (ASP.NET Core Blazor Web, Blazor Hybrid / .NET MAUI, Razor Class Library, Web API RESTful, Entity Framework Core, ASP.NET Core Identity e JWT).

### Avaliação do Alcance dos Objetivos
*(A preencher continuamente à medida que as etapas forem concluídas.)*

---

## 2. Arquitetura da Solução

A solução é composta por quatro projetos em `MyHotels.sln` que partilham uma **única base de dados SQL Server LocalDB**:

1. **`MyHotels` (Backoffice — Blazor Web App / Interactive Server):** Aplicação exclusiva para Administradores e Funcionários, ligada diretamente à base de dados via `ApplicationDbContext` e LINQ.
2. **`RESTfulAPI` (Backend — ASP.NET Core Web API):** API RESTful com Swagger e Dev Tunnel que expõe os dados de forma controlada para os frontends públicos, utilizando Identity + JWT.
3. **`RCLMyHotels` (Razor Class Library):** Biblioteca partilhada com a interface gráfica única (sliders, catálogo, carrinho, reservas) e CSS comum.
4. **`MyHotelsWeb` (Blazor Web) & `MyHotelsMAUI` (Blazor Hybrid):** Aplicações hospedeiras que consomem a `RCLMyHotels` para Web e dispositivos nativos.

---

## 3. Modelo de Dados (MER)

```mermaid
erDiagram
    Hotel ||--o{ Alojamento : "tem"
    Hotel ||--o{ Reserva : "recebe"
    Categoria ||--o{ Categoria : "subcategoria (0..1)"
    Categoria }o--o{ Alojamento : "classifica (N:M)"
    ModoDisponibilizacao ||--o{ Alojamento : "define"
    ApplicationUser ||--o{ Alojamento : "fornece (0..1)"
    ApplicationUser ||--o{ Reserva : "efetua"
    Reserva ||--|{ ItemReserva : "contem"
    Alojamento ||--o{ ItemReserva : "incluido em"
```

### Entidades Principais
- **`Hotel`:** Hotéis e aparthoteis (`Id`, `Nome`, `Tipo`, `Estrelas`, `Localizacao`, `Descricao`, `Imagem`, `Ativo`).
- **`Categoria`:** Classificação dos alojamentos com suporte a subcategorias (`CategoriaPaiId`) e relação `N:M` com `Alojamento`.
- **`ModoDisponibilizacao`:** Define a modalidade do alojamento e se está disponível para reserva (`ParaReserva`) ou apenas para listagem.
- **`Alojamento`:** Quartos e apartamentos (`PrecoBase`, `PercentagemLucro`, `PrecoFinal`, `Stock`, `Disponivel`, `Ativo`, `CapacidadePessoas`, `Imagem`).
- **`Reserva` & `ItemReserva`:** Cabeçalho da reserva (associado a um único `Hotel` e a um `Cliente`) e respetivas linhas com quantidade e preço unitário histórico.
- **`ApplicationUser`:** Extensão de `IdentityUser` com `Nome`, `Apelido`, `NIF`, `Morada`, `Localidade`, `Estado` (`Pendente` / `Ativo`) e `DataRegisto`.

---

## 4. Regras de Negócio

*(Secção viva — atualizada a cada funcionalidade implementada.)*

1. **Unicidade de Hotel por Reserva:** Cada `Reserva` pode conter um ou mais alojamentos (e múltiplas unidades de cada), mas todos têm de pertencer a um único `Hotel` ou `Aparthotel`.
2. **Cálculo de Preço Final:** O `PrecoBase` é definido pelo fornecedor; o `PrecoFinal` apresentado ao cliente resulta da aplicação de uma percentagem de lucro (`PercentagemLucro`) no Backoffice.
3. **Alojamentos para Reserva vs. Só Listagem:** Apenas alojamentos cujo `ModoDisponibilizacao` tenha `ParaReserva = true`, estejam `Ativo = true`, `Disponivel = true` e com `Stock > 0` podem ser efetivamente reservados.
4. **Registo e Aprovação de Clientes:** Um novo utilizador registado no frontend público recebe o perfil `Cliente` no estado `Pendente`, só podendo passar a `Ativo` por ação de um `Funcionário` ou `Administrador` no Backoffice.
5. **Preservação de Histórico:** O `ItemReserva` guarda o `PrecoUnitario` no momento da reserva para que alterações futuras de preço não afetem reservas anteriores.
6. **Eliminação Segura:** Registos com dependências (ex.: alojamentos ou clientes com reservas associadas) não devem ser apagados fisicamente, recorrendo-se à inativação lógica (`Ativo = false` ou `Estado = "Inativo"`).
7. **Hierarquia de Gestão de Utilizadores e Proteção da Própria Conta:** Apenas `Administrador` pode criar, editar ou atribuir/retirar os perfis `Administrador` e `Funcionario`; um `Funcionario` apenas pode gerir contas de `Cliente` e `Fornecedor`. Nenhum utilizador pode desativar ou eliminar a própria conta nem remover de si próprio o perfil `Administrador` (validado na interface e no servidor).
8. **Workflow de Reservas, Pagamento Simulado e Segurança na API:** Uma reserva é criada no estado `Pendente` com desconto imediato de stock e cálculo do `ValorTotal = PrecoFinal × Quantidade × Noites` exclusivamente no servidor. Na API, o `ClienteId` é sempre extraído do Token JWT (`ClaimTypes.NameIdentifier`) e a simulação de pagamento (`4242...` aprovado com referência `SIM-...`; `4000...` recusado com HTTP `402 Payment Required`) ocorre antes de alterar stocks, nunca persistindo dados de cartão na base de dados. No Backoffice, a rejeição devolve stock (`Disponivel = true` se stock `> 0`) e a expedição (`Expedida` com voucher `MYH-XXXXXX`) exige que a reserva esteja `Confirmada` e `Pago = true`.

---

## 5. Completude das Funcionalidades Implementadas

### 5.1 Backoffice (`MyHotels`) — Gestão de Utilizadores e Reservas
- **Gestão de Utilizadores (`UtilizadorPages/`):** Listagem em `QuickGrid` com paginação e filtros (pesquisa por nome/email/NIF, perfil e estado), criação, edição, detalhes e eliminação segura. Implementada aprovação rápida de clientes (`Pendente` ↔ `Ativo`, definindo também `EmailConfirmed = true`), controlo rigoroso de permissões (`Administrador` vs. `Funcionario`), proteção contra auto-desativação/auto-eliminação, DTOs contra *over-posting* e bloqueio `<fieldset disabled>` anti-duplo clique.
- **Gestão de Reservas (`ReservaPages/`):** Listagem em `QuickGrid` com filtros (estado, hotel, cliente e intervalo de datas de check-in) e indicadores de resumo; gestão completa do ciclo de vida (`Confirmar`, `Rejeitar` com reposição automática de stock, `Simular Pagamento` e `Expedir Documentos` com geração de voucher `MYH-XXXXXX`); página de criação de reservas no Backoffice respeitando todas as regras de negócio.

### 5.2 API RESTful (`RESTfulAPI`) — Autenticação JWT e Reservas
- **Autenticação (`Controllers/AuthController.cs`):**
  - `POST /api/auth/register` (`[AllowAnonymous]`): registo de cliente no estado `Pendente` com atribuição do perfil `Cliente` (`201 Created`, sem emissão de token).
  - `POST /api/auth/login` (`[AllowAnonymous]`): validação de credenciais via `UserManager` (`401 Unauthorized` se inválidas), bloqueio de contas `Pendente`/`Inativo` (`403 Forbidden`) e emissão de Token JWT (`HS256`, validade 8 horas) com *claims* de identidade e *roles* (`200 OK`).
  - `GET /api/auth/me` (`[Authorize]`): leitura das *claims* do utilizador autenticado diretamente a partir do JWT.
- **Reservas (`Repositories/IReservaRepository.cs`, `ReservaRepository.cs`, `Services/PagamentoSimulado.cs`, `Controllers/ReservasController.cs`):**
  - `POST /api/reservas` (`[Authorize]`): valida datas, hotel ativo, unicidade de hotel por reserva, alojamentos ativos/disponíveis com `ParaReserva = true`, agrupamento anti-duplicação de itens e stock suficiente; calcula `ValorTotal` no servidor, executa simulação de pagamento (`201 Created` / `402 Payment Required` / `400 Bad Request`), desconta stocks e grava `Reserva` + `ItemReserva`.
  - `GET /api/reservas/minhas` e `GET /api/reservas/{id}` (`[Authorize]`): devolvem o histórico e o detalhe das reservas filtrados estritamente pelo `ClienteId` do Token JWT.
  - Todos os endpoints validados em Swagger com autenticação `Bearer` (`Authorize`).

### 5.3 Biblioteca Partilhada (`RCLMyHotels`) — Serviços de Cliente (Web & MAUI)
- **Abstração de armazenamento (`Data/Interfaces/IArmazenamentoLocal.cs`):** Contrato partilhado para persistência segura de sessão e carrinho nas plataformas Web (`ProtectedLocalStorage`) e MAUI (`SecureStorage`).
- **Autenticação no cliente (`JwtAuthStateProvider.cs`, `AuthService.cs`):** Descodificação do payload JWT, verificação automática da data de expiração (`exp`), notificação em tempo real do estado de autenticação (`AuthenticationStateProvider`) e comunicação HTTP com `/api/auth/*`.
- **Carrinho e Reservas (`CarrinhoService.cs`, `ReservaService.cs`):** Gestão de itens e quantidades com bloqueio de mistura de hotéis diferentes, evento `OnChange` para atualização reativa da interface, persistência local do carrinho (preservado durante o fluxo de login) e envio autenticado (`Authorization: Bearer <token>`) para `/api/reservas`.
- **Páginas Públicas Partilhadas (`RCLMyHotels/Pages/`):**
  - `Login.razor` (`/login`) com suporte a retorno seguro (`?voltar=...`) e aviso quando já autenticado;
  - `Registo.razor` (`/registo`) com todos os campos específicos de Cliente, confirmação de palavra-passe e indicação de estado `Pendente` de aprovação;
  - `Carrinho.razor` (`/carrinho`) com atualização reativa (`IDisposable` + `OnChange`), controlo de quantidades limitado ao stock e indicação da unicidade de hotel;
  - `Checkout.razor` (`/checkout`) com deteção de utilizador anónimo (encaminhando para `/login?voltar=checkout` sem perder o carrinho), seleção de datas Check-in/Check-out, cálculo dinâmico de noites e pagamento simulado com cartões de teste (`4242...` / `4000...`);
  - `MinhasReservas.razor` (`/minhas-reservas`) com listagem histórica, estado de pagamento, itens reservados e identificação do voucher `MYH-XXXXXX` quando expedida.

- **Menu de Navegação Partilhado (`RCLMyHotels/Shared/NavMenu.razor`):** Menu único para Web e MAUI com contador reativo do carrinho (subscrito a `ICarrinhoService.OnChange` com `IDisposable`) e controlo dinâmico de sessão (`<AuthorizeView>`).

### 5.4 Aplicações Hospedeiras (`MyHotelsWeb` e `MyHotelsMAUI`)
- **`MyHotelsWeb` (Blazor Web Interactive Server):** Implementação de `ArmazenamentoNavegador` (`ProtectedLocalStorage`), configuração de `Api:BaseUrl` em `appsettings.json`, desativação de pré-renderização (`new InteractiveServerRenderMode(prerender: false)` em `App.razor`), registo DI com ciclo de vida `AddScoped` (isolamento por utilizador), `<CascadingAuthenticationState>` + `<AuthorizeRouteView>` e descoberta de rotas da RCL (`AdditionalAssemblies` / `AddAdditionalAssemblies`).
- **`MyHotelsMAUI` (Blazor Hybrid — Windows/Android):** Implementação de `ArmazenamentoMaui` (`SecureStorage.Default` com *fallback* para `Preferences.Default`), configuração de `HttpClient` (`ApiBaseUrl` compatível com `localhost` em Windows e Dev Tunnel em Android), registo DI em `MauiProgram.cs` (`AddSingleton`), `<CascadingAuthenticationState>` e `AdditionalAssemblies` em `Routes.razor`.

*(Módulos de Catálogo da Pessoa A no Backoffice/API/RCL a integrar no merge final.)*

---

## 6. Credenciais de Acesso (Utilizadores de Teste)

| Perfil / Role | Email / Username | Password | Estado |
| :--- | :--- | :--- | :--- |
| Administrador | `admin@myhotels.pt` | `Admin#123` | Ativo |
| Funcionário | `func@myhotels.pt` | `Func#123` | Ativo |
| Cliente | `cliente@myhotels.pt` | `Cliente#123` | Ativo |

---

## 7. Principais Dificuldades e Como Foram Superadas

- **Modelação de múltiplas categorias por alojamento e subcategorias:** Optou-se por uma relação `N:M` nativa em EF Core 8 entre `Alojamento` e `Categoria`, complementada por uma auto-referência opcional (`CategoriaPaiId`) em `Categoria`, permitindo classificar e filtrar alojamentos nos frisos deslizantes por múltiplos critérios sem duplicar registos.
- **Múltiplos caminhos de eliminação em cascata no SQL Server:** Como `ItemReserva` é alcançável a partir de `Hotel` tanto via `Alojamento` como via `Reserva`, o SQL Server rejeita múltiplos caminhos de `CASCADE DELETE`. Configurou-se `DeleteBehavior.Restrict` em `OnModelCreating`, resolvendo o erro e garantindo integridade referencial.
- **Referência `Microsoft.AspNetCore.App` numa RCL partilhada com MAUI:** O template inicial da `RCLMyHotels` incluía `<FrameworkReference Include="Microsoft.AspNetCore.App" />`, o que impedia a compilação do `MyHotelsMAUI` para `iossimulator-x64` e `maccatalyst-x64`. Substituiu-se pelo pacote multiplataforma `Microsoft.AspNetCore.Components.Web` e removeu-se o `NavMenu.razor` duplicado dos projetos hospedeiros.
- **Serialização JSON de entidades relacionadas na API:** Para devolver diretamente as entidades de domínio sem criar ciclos infinitos (ex.: `Hotel` ↔ `Alojamento`), configurou-se `ReferenceHandler.IgnoreCycles` nas opções JSON dos Controllers da `RESTfulAPI`.
- **Eliminação do problema N+1 na listagem de utilizadores e perfis:** Em vez de invocar `UserManager.GetRolesAsync` dentro de um ciclo sobre cada utilizador (`N+1` idas à base de dados), carregaram-se todos os utilizadores e respetivos papéis em apenas **2 consultas fixas** (`Users` com `.AsNoTracking()` e um `join` entre `UserRoles` e `Roles` indexado num `Dictionary` em memória).
- **Gestão do ciclo de vida do `DbContext`/`UserManager` e parâmetros `?id=` em Blazor Server:** Para evitar concorrência e instâncias de longa duração em componentes interativos, recorreu-se a `IDbContextFactory<ApplicationDbContext>` e `IServiceScopeFactory` para escopos curtos por operação, bem como `OnParametersSetAsync` com guarda de identificador (`idCarregado`) nas páginas com query string `?id=`.
- **Partilha de autenticação JWT e persistência entre Web e MAUI na `RCLMyHotels`:** Como o armazenamento local difere entre browser e dispositivos nativos, criou-se o contrato `IArmazenamentoLocal` na RCL e adicionou-se o pacote multiplataforma `Microsoft.AspNetCore.Components.Authorization`, garantindo 100% de reutilização dos serviços `JwtAuthStateProvider`, `AuthService`, `CarrinhoService` e `ReservaService` em Web, Windows e Android.

---

## 8. Análise Autocrítica e Conclusão

*(A preencher na fase final do projeto.)*
