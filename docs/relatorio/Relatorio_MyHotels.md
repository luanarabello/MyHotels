# Relatório do Trabalho Prático — MyHotels

**Unidade Curricular:** Programação Web (2026/2027 — 1º Semestre)  
**Instituição:** Instituto Superior de Engenharia de Coimbra (ISEC/IPC)  
**Curso:** Licenciatura em Engenharia Informática — Regime Diurno (D)  
**Autores:**
- **Luana Senra Rabello** — Nº `2024129510` — Ramo de Desenvolvimento de Aplicações (DA) — Diurno (`D`)
- **Thuane Vitória Vieira de Lyra** — Nº `2024144204` — Ramo de Sistemas de Informação (SI) — Diurno (`D`)

---

## 1. Introdução e Objetivos

O presente trabalho prático tem como objetivo o desenvolvimento da plataforma **MyHotels**, uma prova de conceito para a gestão e reserva de alojamentos (quartos e apartamentos) de uma cadeia de hotéis e aparthoteis, implementada com base no ecossistema **.NET 8** (ASP.NET Core Blazor Web, Blazor Hybrid / .NET MAUI, Razor Class Library, Web API RESTful, Entity Framework Core, ASP.NET Core Identity e JWT).

### Avaliação do Alcance dos Objetivos

Os objetivos definidos no enunciado foram **plenamente alcançados** na sua vertente funcional, arquitetural e visual:

- **Arquitetura obrigatória cumprida na íntegra:** Solução composta por 5 projetos em `MyHotels.sln` partilhando uma **única base de dados SQL Server LocalDB** (`MyHotelsBD`), com o Backoffice (`MyHotels`) ligado diretamente à base de dados via EF Core + LINQ, a `RESTfulAPI` a mediar todo o acesso dos frontends públicos via **Dev Tunnel** com **Identity Core + JWT** e **Swagger**, e uma interface única em `RCLMyHotels` consumida tanto por `MyHotelsWeb` como por `MyHotelsMAUI`.
- **Interface gráfica fiel ao template obrigatório:** Ambas as aplicações públicas partilham uma única folha de estilos (`RCLMyHotels/wwwroot/app.css`) reproduzindo a barra de navegação superior horizontal, o friso deslizante de hotéis/aparthoteis, o friso de categorias e subcategorias, o palco central de alojamentos com navegação lateral por setas e o rodapé *"A nossa sugestão"* com destaque aleatório.
- **Ciclo completo de negócio validado ponta-a-ponta:** Foram testados com sucesso o registo público de clientes no estado `Pendente`, o bloqueio de login antes de aprovação (`HTTP 403`), a aprovação no Backoffice, a exploração do catálogo, o carrinho com unicidade de hotel, o checkout com pagamento simulado (`HTTP 201` / `HTTP 402`), a consulta de histórico em Web e MAUI, e a confirmação/rejeição/expedição de reservas no Backoffice com atualização automática de stocks.

---

## 2. Arquitetura da Solução

A solução é composta por **cinco projetos** em `MyHotels.sln` que partilham uma **única base de dados SQL Server LocalDB** (`MyHotelsBD`):

1. **`MyHotels` (Backoffice — Blazor Web App / Interactive Server):** Aplicação exclusiva para `Administrador` e `Funcionário`, ligada diretamente à base de dados via `ApplicationDbContext` (EF Core) e LINQ, sem passar pela API.
2. **`RESTfulAPI` (Backend — ASP.NET Core Web API):** API RESTful com **Swagger** e **Dev Tunnel** que expõe os endpoints públicos e autenticados para os frontends, utilizando **ASP.NET Core Identity Core + JWT** e servindo também as imagens carregadas no Backoffice em `/img`.
3. **`RCLMyHotels` (Razor Class Library):** Biblioteca única partilhada contendo a interface gráfica comum (páginas, sliders, menu de navegação), a folha de estilos única (`wwwroot/app.css`), os contratos/serviços de cliente (`CatalogoService`, `AuthService`, `CarrinhoService`, `ReservaService`, `JwtAuthStateProvider`) e a configuração centralizada da API (`ApiConfig.cs`).
4. **`MyHotelsWeb` (Frontend Web — Blazor Web App / Interactive Server):** Aplicação hospedeira Web que consome a `RCLMyHotels`, utilizando `ProtectedLocalStorage` (`ArmazenamentoNavegador`) e registo de serviços com ciclo de vida `AddScoped`.
5. **`MyHotelsMAUI` (Frontend Nativo — .NET MAUI Blazor Hybrid):** Aplicação hospedeira multiplataforma (Windows/Android) que consome exatamente a mesma `RCLMyHotels`, utilizando `SecureStorage.Default` (`ArmazenamentoMaui`) e registo de serviços com ciclo de vida `AddSingleton`.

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
- **`Categoria`:** Classificação dos alojamentos com suporte a subcategorias (`CategoriaPaiId`), ordem de apresentação (`Ordem >= 1`) e relação `N:M` com `Alojamento`.
- **`ModoDisponibilizacao`:** Define a modalidade do alojamento e se está disponível para reserva (`ParaReserva`) ou apenas para listagem.
- **`Alojamento`:** Quartos e apartamentos (`PrecoBase`, `PercentagemLucro`, `PrecoFinal`, `Stock`, `Disponivel`, `Ativo`, `CapacidadePessoas`, `Imagem`).
- **`Reserva` & `ItemReserva`:** Cabeçalho da reserva (associado a um único `Hotel` e a um `Cliente`) e respetivas linhas com quantidade e preço unitário histórico.
- **`ApplicationUser`:** Extensão de `IdentityUser` com `Nome`, `Apelido`, `NIF`, `Morada`, `Localidade`, `Estado` (`Pendente` / `Ativo`) e `DataRegisto`.

---

## 4. Regras de Negócio

1. **Unicidade de Hotel por Reserva:** Cada `Reserva` pode conter um ou mais alojamentos (e múltiplas unidades de cada), mas todos têm de pertencer a um único `Hotel` ou `Aparthotel`.
2. **Cálculo de Preço Final:** O `PrecoBase` é definido pelo fornecedor/gestor; o `PrecoFinal` apresentado ao cliente resulta da aplicação de uma percentagem de lucro (`PercentagemLucro`) no Backoffice (`PrecoBase * (1 + PercentagemLucro / 100)`), calculado em tempo real na interface e recalculado definitivamente no servidor antes de gravar.
3. **Alojamentos para Reserva vs. Só Listagem:** Apenas alojamentos cujo `ModoDisponibilizacao` tenha `ParaReserva = true`, estejam `Ativo = true`, `Disponivel = true` e com `Stock > 0` podem ser efetivamente reservados; os restantes aparecem no catálogo público apenas para consulta.
4. **Registo e Aprovação de Clientes:** Um novo utilizador registado no frontend público recebe o perfil `Cliente` no estado `Pendente`, só podendo passar a `Ativo` por ação de um `Funcionário` ou `Administrador` no Backoffice.
5. **Preservação de Histórico:** O `ItemReserva` guarda o `PrecoUnitario` no momento da reserva para que alterações futuras de preço não afetem reservas anteriores.
6. **Eliminação Segura e Integridade Referencial:** Registos com dependências não podem ser eliminados fisicamente (validado tanto na interface como no servidor):
   - **Hotéis** com alojamentos ou reservas associadas não podem ser apagados, oferecendo-se a inativação lógica (`Ativo = false`);
   - **Categorias** com subcategorias ou alojamentos associados não podem ser apagadas;
   - **Modos de Disponibilização** atribuídos a alojamentos não podem ser apagados;
   - **Alojamentos** já incluídos em reservas/vendas (`ItensReserva`) ou **Clientes** com reservas associadas não podem ser apagados, recorrendo-se à inativação lógica (`Ativo = false` ou `Estado = "Inativo"`).
7. **Hierarquia, Ordem e Exclusividade de Categorias:**
   - A ordem de apresentação das categorias (`Ordem`) deve ser sempre maior ou igual a `1`.
   - Na edição de categorias, impede-se a definição da própria categoria ou de qualquer subcategoria descendente como `CategoriaPaiId` (prevenção de ciclos).
   - Na classificação `N:M` de alojamentos, não é permitido combinar categorias da árvore **Quartos** com categorias da árvore **Apartamentos** no mesmo alojamento, mantendo-se livres as restantes categorias (como **Comodidades**).
   - Ao filtrar alojamentos por uma categoria pai (ex.: *Quartos*), incluem-se automaticamente todos os alojamentos classificados nas suas subcategorias descendentes (ex.: *Quarto Standard* e *Suíte*).
8. **Gestão Segura de Imagens:** O carregamento de imagens valida a extensão (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`), o tipo MIME (`image/*`) e o limite de 2 MB, gerando nomes únicos (`GUID`) em `wwwroot/img/` para evitar colisões e *path traversal*, e removendo ficheiros órfãos ou substituídos apenas após confirmação na base de dados.
9. **Hierarquia de Gestão de Utilizadores e Proteção da Própria Conta:** Apenas `Administrador` pode criar, editar ou atribuir/retirar os perfis `Administrador` e `Funcionario`; um `Funcionario` apenas pode gerir contas de `Cliente` e `Fornecedor`. Nenhum utilizador pode desativar ou eliminar a própria conta nem remover de si próprio o perfil `Administrador` (validado na interface e no servidor).
10. **Workflow de Reservas, Pagamento Simulado e Segurança na API:** Uma reserva é criada no estado `Pendente` com desconto imediato de stock e cálculo do `ValorTotal = PrecoFinal × Quantidade × Noites` exclusivamente no servidor. Na API, o `ClienteId` é sempre extraído do Token JWT (`ClaimTypes.NameIdentifier`) e a simulação de pagamento (`4242...` aprovado com referência `SIM-...`; `4000...` recusado com HTTP `402 Payment Required`) ocorre antes de alterar stocks, nunca persistindo dados de cartão na base de dados. No Backoffice, a rejeição devolve stock (`Disponivel = true` se stock `> 0`) e a expedição (`Expedida` com voucher `MYH-XXXXXX`) exige que a reserva esteja `Confirmada` e `Pago = true`.

---

## 5. Completude das Funcionalidades Implementadas

### 5.1 Backoffice (`MyHotels`)
- **Layout, Navegação e Serviço de Imagens (`Components/Layout/`, `Home.razor`, `Sobre.razor`, `Services/ImagemService.cs`):**
  - Adaptação do `MainLayout` e `NavMenu` com identidade visual MyHotels, secções **Catálogo** e **Operações** protegidas com `<AuthorizeView Roles="Administrador,Funcionario">`, página inicial `Home.razor` com indicadores em tempo real, página `Sobre.razor` (`/sobre`), `ImagemService` (upload validado até 2 MB com fallback `placeholder.svg`) e localização `pt-PT` (`UseRequestLocalization`).
- **CRUD de Hotéis e Aparthoteis (`HotelPages/` — `/hoteis`):** Listagem com filtros (texto, tipo e estado), criação, edição, detalhes com alojamentos associados, upload/remoção de imagem, ativação/inativação rápida e bloqueio de eliminação se existirem alojamentos ou reservas.
- **CRUD de Categorias e Subcategorias (`CategoriaPages/` — `/categorias`):** Listagem hierárquica com filtros por texto, nível e categoria pai; suporte a `CategoriaPaiId`; validação `Ordem >= 1`; prevenção de ciclos; upload de imagem; bloqueio de eliminação se existirem subcategorias ou alojamentos.
- **CRUD de Modos de Disponibilização (`ModoDispPages/` — `/modos-disponibilizacao`):** Gestão de modalidades (`ParaReserva` vs. `Apenas Listagem`), alternância rápida na listagem, filtros por finalidade e bloqueio de eliminação quando em uso.
- **CRUD de Alojamentos (`AlojamentoPages/` — `/alojamentos`):** Listagem em `QuickGrid` com ordenação, paginação (5/10/20), filtros combináveis (texto, hotel, categoria hierárquica, modo e estado/stock), ajuste rápido de stock (`−`/`+`) e ativar/inativar; formulários com seleção múltipla `N:M` agrupada (exclusividade **Quartos** ↔ **Apartamentos**), cálculo em tempo real e no servidor de `PrecoFinal`, associação opcional a `Fornecedor`, upload de imagem e bloqueio de eliminação se existirem vendas (`ItensReserva`).
- **Gestão de Utilizadores (`UtilizadorPages/` — `/utilizadores`):** Listagem em `QuickGrid` com paginação e filtros (pesquisa por nome/email/NIF, perfil e estado), criação, edição, detalhes e eliminação segura; aprovação rápida de clientes (`Pendente` ↔ `Ativo`, definindo `EmailConfirmed = true`), controlo rigoroso de permissões (`Administrador` vs. `Funcionario`), proteção contra auto-desativação/auto-eliminação, DTOs contra *over-posting* e `<fieldset disabled>`.
- **Gestão de Reservas (`ReservaPages/` — `/reservas`):** Listagem em `QuickGrid` com filtros (estado, hotel, cliente e intervalo de datas de check-in) e indicadores de resumo; gestão completa do ciclo de vida (`Confirmar`, `Rejeitar` com reposição automática de stock, `Simular Pagamento` e `Expedir Documentos` com geração de voucher `MYH-XXXXXX`); criação de reservas no Backoffice.

### 5.2 API RESTful (`RESTfulAPI`)
- **Catálogo Público (`Repositories/` & `Controllers/`):**
  - `IHotelRepository`/`HotelRepository` + `HotelsController` (`GET /api/hotels` com filtros por localização, estrelas e tipo; `GET /api/hotels/{id}`).
  - `ICategoriaRepository`/`CategoriaRepository` + `CategoriasController` (`GET /api/categorias?apenasPrincipais=...` ordenado por `Ordem`; `GET /api/categorias/{id}`).
  - `IAlojamentoRepository`/`AlojamentoRepository` + `AlojamentosController` (`GET /api/alojamentos` com filtros por `hotelId`, `categoriaId` hierárquico com subcategorias, `estrelas` e `localizacao`; `GET /api/alojamentos/{id}`; `GET /api/alojamentos/destaque` aleatório).
  - Exposição da pasta `MyHotels/wwwroot/img/` na rota `/img` da API para partilha de imagens com `MyHotelsWeb` e `MyHotelsMAUI` (incluindo Android via Dev Tunnel).
- **Autenticação JWT (`Controllers/AuthController.cs`):**
  - `POST /api/auth/register` (`[AllowAnonymous]`): registo de cliente no estado `Pendente` com perfil `Cliente` (`201 Created`).
  - `POST /api/auth/login` (`[AllowAnonymous]`): validação via `UserManager` (`401`), bloqueio de contas `Pendente`/`Inativo` (`403`) e emissão de Token JWT (`HS256`, 8h) com *claims* e *roles* (`200 OK`).
  - `GET /api/auth/me` (`[Authorize]`): leitura das *claims* do utilizador autenticado.
- **Reservas (`IReservaRepository`, `ReservaRepository`, `PagamentoSimulado`, `ReservasController`):**
  - `POST /api/reservas` (`[Authorize]`): valida datas, hotel ativo, unicidade de hotel, alojamentos ativos/disponíveis com `ParaReserva = true` e stock; calcula `ValorTotal` no servidor, simula pagamento (`201` / `402` / `400`), desconta stocks e grava `Reserva` + `ItemReserva`.
  - `GET /api/reservas/minhas` e `GET /api/reservas/{id}` (`[Authorize]`): histórico e detalhe filtrados pelo `ClienteId` do JWT.

### 5.3 Biblioteca Partilhada (`RCLMyHotels`) — UI Única & Serviços (Web + MAUI)
- **Folha de Estilos Única (`wwwroot/app.css`) & Placeholder (`wwwroot/img/placeholder.svg`):** CSS único partilhado por Web e MAUI com tipografia *Montserrat* seguindo o template obrigatório da Secção 6 do enunciado (barra de navegação horizontal no topo, friso superior azul, friso de categorias/subcategorias, palco creme `#faefe0` com friso central de alojamentos e rodapé *"A nossa sugestão"*).
- **Serviços (`Data/Services/`):**
  - `CatalogoService` (`ICatalogoService`): consome os endpoints públicos de catálogo da API via `HttpClient` com normalização automática das URLs de imagens.
  - `IArmazenamentoLocal`, `JwtAuthStateProvider` e `AuthService`: descodificação e validação de expiração do JWT e comunicação com `/api/auth/*`.
  - `CarrinhoService` (`ICarrinhoService`) e `ReservaService` (`IReservaService`): carrinho reativo (`OnChange`), bloqueio de mistura de hotéis, persistência local e envio autenticado (`Bearer`) para `/api/reservas`.
- **Páginas Públicas & Menu Partilhado (`Pages/` & `Shared/NavMenu.razor`):**
  - `Home.razor` (`/` e `/catalogo`): 3 frisos deslizantes (*Hotéis & Aparthoteis*, *Categorias/Subcategorias*, *Alojamentos*), filtros rápidos (localização/estrelas) e destaque aleatório *"A nossa sugestão"*.
  - `AlojamentoDetalhes.razor` (`/alojamento/{id}`): características completas, hotel, modalidade, preço final, disponibilidade/stock, seletor de quantidade e botão **"Reservar"** integrado com `ICarrinhoService`.
  - `Login.razor` (`/login`), `Registo.razor` (`/registo`), `Carrinho.razor` (`/carrinho`), `Checkout.razor` (`/checkout`) e `MinhasReservas.razor` (`/minhas-reservas`).
  - `Shared/NavMenu.razor`: menu único com contador reativo do carrinho e `<AuthorizeView>`.

### 5.4 Aplicações Hospedeiras (`MyHotelsWeb` e `MyHotelsMAUI`) e Dev Tunnel (`RCLMyHotels/ApiConfig.cs`)
- **Configuração centralizada da API (`RCLMyHotels/ApiConfig.cs`):** Centraliza o URL do **Dev Tunnel** persistente e público da `RESTfulAPI` (`DevTunnelUrl`) bem como a alternativa local (`LocalUrl`), disponibilizando `CriarHttpClient()` com o cabeçalho `X-Tunnel-Skip-AntiPhishing-Page: true` para comunicação fiável em desenvolvimento.
- **`MyHotelsWeb` (Blazor Web Interactive Server):** `ArmazenamentoNavegador` (`ProtectedLocalStorage`), `HttpClient` criado via `ApiConfig.CriarHttpClient(...)` (com suporte opcional a *override* em `appsettings.json`), `prerender: false` em `App.razor`, registo DI `AddScoped` (`IAuthService`, `ICarrinhoService`, `IReservaService`, `ICatalogoService`), `<CascadingAuthenticationState>` + `<AuthorizeRouteView>` e descoberta de rotas da `RCLMyHotels` (`AdditionalAssemblies`).
- **`MyHotelsMAUI` (Blazor Hybrid — Windows/Android):** `ArmazenamentoMaui` (`SecureStorage.Default` com *fallback* para `Preferences.Default`), `HttpClient` criado via `ApiConfig.CriarHttpClient()`, registo DI `AddSingleton` (incluindo `ICatalogoService`), `<CascadingAuthenticationState>` e `AdditionalAssemblies` em `Routes.razor`, e perfil Windows *unpackaged* (`<WindowsPackageType>None</WindowsPackageType>`).

---

## 6. Credenciais de Acesso (Utilizadores de Teste) e Execução

| Perfil / Role | Email / Username | Password | Estado | Aplicação |
| :--- | :--- | :--- | :--- | :--- |
| Administrador | `admin@myhotels.pt` | `Admin#123` | Ativo | Backoffice (`MyHotels`) |
| Funcionário | `func@myhotels.pt` | `Func#123` | Ativo | Backoffice (`MyHotels`) |
| Cliente | `cliente@myhotels.pt` | `Cliente#123` | Ativo | Frontends (`MyHotelsWeb` / `MyHotelsMAUI`) |
| Cliente | `maria.silva@exemplo.com` | `Cliente#123` | Ativo | Frontends (`MyHotelsWeb` / `MyHotelsMAUI`) |
| Cliente | `joao.pendente@exemplo.com` | `Cliente#123` | Pendente | Teste de bloqueio (`403`) e aprovação no Backoffice |
| Fornecedor | `fornecedor@myhotels.pt` | `Forn#123` | Ativo | Associado a alojamentos no Backoffice |

> **Nota sobre o Dev Tunnel:** Durante a fase de desenvolvimento, a comunicação entre os frontends (`MyHotelsWeb` e `MyHotelsMAUI`) e a `RESTfulAPI` é feita através de um **Dev Tunnel** persistente e público configurado em `RCLMyHotels/ApiConfig.cs`. Caso a solução seja executada noutro computador com um novo Dev Tunnel no Visual Studio, basta atualizar a constante `DevTunnelUrl` nesse ficheiro (ou apontar `BaseUrl` para `LocalUrl` em testes estritamente locais).

---

## 7. Testes Realizados e Evidências

Para validar o cumprimento integral dos requisitos funcionais, das regras de negócio e da arquitetura obrigatória, foi executada uma bateria de testes ponta-a-ponta abrangendo a `RESTfulAPI` (Swagger + Dev Tunnel), o Backoffice (`MyHotels`), o Frontend Web (`MyHotelsWeb`) e a aplicação nativa (`MyHotelsMAUI`).

### 7.1 Matriz de Casos de Teste

| ID | Módulo / Plataforma | Cenário Testado | Resultado Esperado | Estado |
| :---: | :--- | :--- | :--- | :---: |
| **T01** | `RESTfulAPI` (Swagger) | Registo público de novo cliente (`POST /api/auth/register`) | Devolve `201 Created`, cria utilizador com role `Cliente` e `Estado = "Pendente"`, sem emitir JWT. | ✅ |
| **T02** | `RESTfulAPI` / `MyHotelsWeb` | Tentativa de login de cliente ainda `Pendente` (`POST /api/auth/login`) | Devolve `403 Forbidden` e impede acesso até aprovação no Backoffice. | ✅ |
| **T03** | `MyHotels` (Backoffice) | Aprovação de cliente (`Pendente` → `Ativo`) por `Administrador`/`Funcionário` | Atualiza `Estado = "Ativo"` e `EmailConfirmed = true`, permitindo login imediato nos frontends. | ✅ |
| **T04** | `MyHotels` (Backoffice) | Gestão de Catálogo (`Hotéis`, `Categorias`, `Modos`, `Alojamentos`) e upload de imagens | Cálculo automático de `PrecoFinal`, validação de exclusividade *Quartos* ↔ *Apartamentos*, upload em `wwwroot/img/` e bloqueio de eliminação com dependências. | ✅ |
| **T05** | `RESTfulAPI` (Swagger) | Criação de reserva com cartão válido `4242...` (`POST /api/reservas` com Bearer JWT) | Devolve `201 Created`, calcula `ValorTotal` no servidor, gera referência `SIM-...` e desconta stock. | ✅ |
| **T06** | `RESTfulAPI` (Swagger) | Simulação de pagamento recusado com cartão `4000...` (`POST /api/reservas`) | Devolve `402 Payment Required` sem criar reserva nem descontar stock. | ✅ |
| **T07** | `RESTfulAPI` / `RCLMyHotels` | Tentativa de misturar alojamentos de dois hotéis distintos na mesma reserva | Rejeitado tanto no `CarrinhoService` (frontend) como no `ReservaRepository` (`400 Bad Request`). | ✅ |
| **T08** | `MyHotels` (Backoffice) | Ciclo de vida da reserva: `Confirmar`, `Expedir` (voucher) e `Rejeitar` | Rejeição repõe stock automaticamente; expedição exige `Confirmada` + `Pago = true` e gera voucher `MYH-XXXXXX`. | ✅ |
| **T09** | `MyHotelsWeb` (Dev Tunnel) | Navegação do catálogo público (3 frisos, filtros hierárquicos e *"A nossa sugestão"*) | Comunicação via Dev Tunnel (`ApiConfig.cs`), carregamento de imagens `/img` e fidelidade ao template da Secção 6. | ✅ |
| **T10** | `MyHotelsMAUI` (Windows) | Interface única com fotografias reais via Dev Tunnel | Mesma UI/CSS da `RCLMyHotels`, 5 hotéis, 12 fotografias reais e destaque aleatório. | ✅ |
| **T11** | `RESTfulAPI` / `MyHotelsWeb` | Tentativa de login de `Administrador` na loja pública | Devolve `403 Forbidden` (acesso exclusivo pelo Backoffice); `ReservasController` exige `[Authorize(Roles = "Cliente")]`. | ✅ |

### 7.2 Evidências Visuais (Capturas de Ecrã)

#### Figura 1 — `RESTfulAPI`: Swagger via Dev Tunnel (`POST /api/reservas` — `201 Created`)
![Swagger via Dev Tunnel](prints/fig1_swagger_devtunnel.png)

**Descrição e objetivo do teste:** Demonstra a exposição controlada dos endpoints da `RESTfulAPI` através de **Swagger** e **Dev Tunnel** (`*.devtunnels.ms`), com autenticação via botão *Authorize* (Token JWT *Bearer*). Comprova que o endpoint `POST /api/reservas` identifica o cliente exclusivamente a partir das *claims* do JWT, valida a regra de unicidade de hotel e o stock disponível, calcula o `ValorTotal` no servidor com base no `PrecoFinal` da base de dados e processa o pagamento simulado (`201 Created` com referência `SIM-...`, ou `402 Payment Required` em caso de recusa).

#### Figura 2 — Backoffice (`MyHotels`): Gestão de Catálogo (Hotéis e Alojamentos)
`![Backoffice Catálogo](prints/fig2_backoffice_catalogo.png)`

**Descrição e objetivo do teste:** Evidencia a aplicação de Gestão de Alojamentos acedida exclusivamente por `Administrador`/`Funcionário`, ligada diretamente à base de dados LocalDB via EF Core e LINQ. Mostra a listagem em `QuickGrid` com ordenação, paginação e filtros combináveis (hotel, categoria hierárquica, modo de disponibilização e estado/stock), bem como a apresentação das imagens carregadas em `wwwroot/img/` e o cálculo do `PrecoFinal` a partir de `PrecoBase` e `PercentagemLucro`.

#### Figura 3 — Backoffice (`MyHotels`): Proteção de Integridade Referencial na Eliminação
![Backoffice Integridade](prints/fig3c_backoffice_integridade.jpg)

**Descrição e objetivo do teste:** Comprova que registos com dependências (hotéis com alojamentos ou reservas associadas) não podem ser eliminados fisicamente, bloqueando a operação e disponibilizando a alternativa de inativação lógica (*Inativar Hotel em vez de Apagar*) para preservar todo o histórico.

#### Figura 4 — Backoffice (`MyHotels`): Gestão de Utilizadores e Hierarquia (`Funcionário`)
![Backoffice Utilizadores](prints/fig3b_backoffice_utilizadores_func.jpg)

**Descrição e objetivo do teste:** Valida a separação de permissões no módulo `/utilizadores`: com sessão iniciada como `Funcionário` (`func@myhotels.pt`), é possível aprovar clientes pendentes (`joao.pendente@exemplo.com`) e gerir contas `Cliente`/`Fornecedor`, mas tanto o `Administrador` como a própria conta (*A tua conta*) ficam restringidos apenas a *Detalhes*, impedindo auto-desativação e auto-eliminação.

#### Figura 5 — Backoffice (`MyHotels`): Listagem e Gestão de Reservas
![Backoffice Reservas](prints/fig3_backoffice_operacoes.jpg)

**Descrição e objetivo do teste:** Comprova a gestão centralizada de reservas em `QuickGrid` com filtros (estado, hotel, cliente e datas de check-in), indicadores de resumo e ações rápidas (`Confirmar`, `Rejeitar` com reposição de stock e `Gerir`).

#### Figura 6 — Backoffice (`MyHotels`): Expedição de Documentos e Voucher
![Backoffice Expedição](prints/fig3d_backoffice_expedicao_voucher.jpg)

**Descrição e objetivo do teste:** Valida a transição de uma reserva confirmada e paga para `Expedida` (`/reservas/details?id=5`), com emissão do comprovativo e voucher único (`MYH-000005`) e atualização imediata do stock do alojamento (*Quarto Familiar Belém*, de 4 para 3 unidades disponíveis).

#### Figura 7 — Frontend Web (`MyHotelsWeb`): Montra Pública segundo o Template Obrigatório
`![Frontend Web Template](prints/fig4_web_catalogo_template.png)`

**Descrição e objetivo do teste:** Demonstra a página inicial da aplicação pública `MyHotelsWeb` a comunicar com a `RESTfulAPI` através do **Dev Tunnel**, cumprindo fielmente o template gráfico obrigatório da Secção 6 do enunciado: barra superior horizontal, friso deslizante de Hotéis/Aparthoteis, friso de Categorias/Subcategorias e filtros, palco creme central com cartões de Alojamentos, preços, disponibilidade e navegação por setas, e rodapé *"A nossa sugestão"* com destaque aleatório (`GET /api/alojamentos/destaque`).

#### Figura 8 — Frontend Web (`MyHotelsWeb`): Bloqueio de Perfis de Backoffice (`403 Forbidden`)
![Bloqueio Admin no Frontend](prints/fig4b_web_bloqueio_admin.png)

**Descrição e objetivo do teste:** Comprova a separação rigorosa de perfis exigida na Secção 8 do enunciado: ao tentar autenticar `admin@myhotels.pt` na aplicação pública, o `AuthController` valida a role `Cliente` e devolve `HTTP 403 Forbidden` com mensagem explicativa em português; como segunda camada de defesa, o `ReservasController` aplica `[Authorize(Roles = "Cliente")]`.

#### Figura 9 — Frontend Web (`MyHotelsWeb`): Detalhes do Alojamento, Carrinho e Checkout
`![Frontend Web Checkout](prints/fig5_web_carrinho_checkout.png)`

**Descrição e objetivo do teste:** Valida o percurso completo de compra/reserva do cliente: visualização das características de um alojamento (`/alojamento/{id}`), adição de unidades ao carrinho (com bloqueio automático se o utilizador tentar combinar dois hotéis diferentes), redirecionamento para autenticação apenas no momento da finalização da reserva (conforme exigido na Secção 1 do enunciado) e submissão do checkout com escolha de datas e pagamento simulado.

#### Figura 10 — Frontend Web (`MyHotelsWeb`): Histórico *Minhas Reservas* e Voucher
![Minhas Reservas](prints/fig5b_web_minhas_reservas.jpg)

**Descrição e objetivo do teste:** Demonstra a página autenticada `/minhas-reservas` via Dev Tunnel (`GET /api/reservas/minhas` filtrado pelo `ClienteId` do JWT), refletindo em tempo real a expedição realizada no Backoffice com o selo `Documentos expedidos · Voucher MYH-000005`.

#### Figura 11 — Frontend Nativo (`MyHotelsMAUI`): Reutilização da UI Única via Dev Tunnel
![Frontend MAUI](prints/fig6_maui_ui_reservas.jpg)

**Descrição e objetivo do teste:** Demonstra a aplicação nativa `.NET MAUI Blazor Hybrid` (`MyHotelsMAUI`) em *Windows Machine* a renderizar exatamente a mesma interface gráfica e folha de estilos única (`RCLMyHotels/wwwroot/app.css`) da versão Web, consumindo os mesmos dados e fotografias reais via `RESTfulAPI` e Dev Tunnel (3 frisos + *"A nossa sugestão"*).

---

## 8. Principais Dificuldades e Como Foram Superadas

- **Modelação de múltiplas categorias por alojamento e subcategorias:** Optou-se por uma relação `N:M` nativa em EF Core 8 entre `Alojamento` e `Categoria`, complementada por uma auto-referência opcional (`CategoriaPaiId`) em `Categoria`, permitindo classificar e filtrar alojamentos nos frisos deslizantes por múltiplos critérios sem duplicar registos.
- **Múltiplos caminhos de eliminação em cascata no SQL Server:** Como `ItemReserva` é alcançável a partir de `Hotel` tanto via `Alojamento` como via `Reserva`, o SQL Server rejeita múltiplos caminhos de `CASCADE DELETE`. Configurou-se `DeleteBehavior.Restrict` em `OnModelCreating`, resolvendo o erro e garantindo integridade referencial.
- **Referência `Microsoft.AspNetCore.App` numa RCL partilhada com MAUI:** O template inicial da `RCLMyHotels` incluía `<FrameworkReference Include="Microsoft.AspNetCore.App" />`, o que impedia a compilação do `MyHotelsMAUI` para `iossimulator-x64` e `maccatalyst-x64`. Substituiu-se pelo pacote multiplataforma `Microsoft.AspNetCore.Components.Web` e removeu-se o `NavMenu.razor` duplicado dos projetos hospedeiros.
- **Serialização JSON de entidades relacionadas na API:** Para devolver diretamente as entidades de domínio sem criar ciclos infinitos (ex.: `Hotel` ↔ `Alojamento`), configurou-se `ReferenceHandler.IgnoreCycles` nas opções JSON dos Controllers da `RESTfulAPI`.
- **Pasta `Services/` excluída da compilação em `MyHotels.csproj`:** O ficheiro de projeto continha regras `<Compile Remove="Services\**" />` que impediam a compilação do `ImagemService`. Removendo esse bloco e registando o serviço em `Program.cs`, o upload e gestão de imagens ficou totalmente operacional.
- **Compatibilidade com Bootstrap 5.1.0 e eliminação de scroll horizontal no `QuickGrid`:** O template Blazor inclui Bootstrap v5.1.0, no qual classes introduzidas no Bootstrap 5.3 (como `bg-*-subtle` e `text-*-emphasis`) não existem, deixando alguns badges com texto branco invisível. Substituíram-se todos os badges (incluindo o badge de voucher expedido em `MinhasReservas.razor`) por classes nativas do Bootstrap 5.1 e compactou-se a grelha `QuickGrid` de Alojamentos de 11 para 6 colunas estruturadas, eliminando o scroll horizontal.
- **Filtragem hierárquica e prevenção de ciclos em Categorias:** Para garantir que filtrar por uma categoria pai (ex.: *Quartos*) devolvesse alojamentos classificados em subcategorias (*Quarto Standard*, *Suíte*), implementou-se uma recolha iterativa dos descendentes (tanto no Backoffice como no `AlojamentoRepository` da API) e bloqueou-se a seleção de descendentes como categoria pai na edição.
- **Partilha de imagens do Backoffice para Web e MAUI (incluindo via Dev Tunnel):** Como as imagens são carregadas no Backoffice (`MyHotels/wwwroot/img/`), configurou-se a `RESTfulAPI` para servir essa pasta em `/img` via `PhysicalFileProvider`, e o `CatalogoService` normaliza automaticamente os caminhos relativos com o `BaseAddress` do `HttpClient`, funcionando de forma transparente em Web, Windows e Android.
- **Frisos deslizantes (sliders) e layout fiel ao template obrigatório sem JavaScript externo:** Implementaram-se o layout de barra superior horizontal (`display: flex !important; flex-direction: row !important;`) e os frisos deslizantes na `RCLMyHotels` combinando CSS `scroll-snap` responsivo com controlo de navegação em C# (setas `‹`/`›`), garantindo comportamento consistente em Blazor Web e Blazor Hybrid (.NET MAUI).
- **Mensagens de erro do Identity em inglês e seed incremental de fotografias:** Implementou-se `PortugueseIdentityErrorDescriber` no Backoffice e na `RESTfulAPI` para apresentar todas as validações de palavra-passe e conta em português, bem como um `Inicializacao.SeedAsync` idempotente (5 hotéis, 12 alojamentos com fotografias reais, 12 categorias/subcategorias, 4 modos e 6 utilizadores).
- **Eliminação do problema N+1 na listagem de utilizadores e perfis:** Em vez de invocar `UserManager.GetRolesAsync` dentro de um ciclo sobre cada utilizador (`N+1` idas à base de dados), carregaram-se todos os utilizadores e respetivos papéis em apenas **2 consultas fixas** (`Users` com `.AsNoTracking()` e um `join` entre `UserRoles` e `Roles` indexado num `Dictionary` em memória).
- **Gestão do ciclo de vida do `DbContext`/`UserManager` e parâmetros `?id=` em Blazor Server:** Para evitar concorrência e instâncias de longa duração em componentes interativos, recorreu-se a `IDbContextFactory<ApplicationDbContext>` e `IServiceScopeFactory` para escopos curtos por operação, bem como `OnParametersSetAsync` com guarda de identificador (`idCarregado`) nas páginas com query string `?id=`.
- **Partilha de autenticação JWT e persistência entre Web e MAUI na `RCLMyHotels`:** Como o armazenamento local difere entre browser e dispositivos nativos, criou-se o contrato `IArmazenamentoLocal` na RCL e adicionou-se o pacote multiplataforma `Microsoft.AspNetCore.Components.Authorization`, garantindo 100% de reutilização dos serviços `JwtAuthStateProvider`, `AuthService`, `CarrinhoService` e `ReservaService` em Web, Windows e Android.
- **Comunicação via Dev Tunnel público e execução de `MyHotelsMAUI` em Windows:** Para evitar que o ecrã anti-phishing dos Dev Tunnels públicos da Microsoft intercetasse respostas JSON do `HttpClient`, centralizou-se a criação do cliente em `RCLMyHotels/ApiConfig.cs` com o cabeçalho `X-Tunnel-Skip-AntiPhishing-Page: true`. Adicionalmente, resolveu-se o erro de lançamento `MsixPackage` no Visual Studio configurando o projeto `MyHotelsMAUI` em modo *unpackaged* (`<WindowsPackageType>None</WindowsPackageType>` e `"commandName": "Project"`).

---

## 9. Análise Autocrítica e Conclusão

### Análise Autocrítica

**Pontos fortes da solução implementada:**
- **Coerência arquitetural e reutilização real de código:** Toda a interface gráfica pública e lógica de cliente residem numa única `RCLMyHotels` com uma única folha de estilos (`app.css`), permitindo manter consistência visual e funcional entre `MyHotelsWeb` e `MyHotelsMAUI` sem duplicação de código.
- **Segurança e integridade no servidor:** Todas as regras críticas (extração do `ClienteId` exclusivamente a partir do Token JWT, recálculo de `PrecoFinal` e `ValorTotal` no servidor, verificação de estado `Ativo`, hierarquia de permissões `Administrador` vs. `Funcionário`, proteção contra auto-eliminação, DTOs contra *over-posting* e inativação lógica para preservar histórico) são validadas do lado do servidor e não apenas na interface.
- **Fidelidade ao template obrigatório e experiência de utilização:** A interface pública respeita integralmente a estrutura de frisos deslizantes, palco central e sugestão aleatória exigida no enunciado, mantendo tempos de resposta rápidos e feedback claro ao utilizador (incluindo alertas para a regra de unicidade de hotel no carrinho e mensagens específicas de pagamento/aprovação).
- **Organização do trabalho em equipa:** A divisão clara de responsabilidades em branches independentes no Git (`feat/catalogo` e `feat/reservas-auth`) apoiada em interfaces/contratos bem definidos permitiu uma integração final limpa na `main` sem conflitos estruturais.

**Aspetos a melhorar / trabalho futuro:**
- **Área dedicada ao perfil `Fornecedor`:** Embora a entidade `Alojamento` já suporte associação opcional a `Fornecedor` e o Backoffice permita gerir utilizadores com esse perfil, uma evolução futura incluiria uma vista própria autenticada para o fornecedor submeter propostas de alojamentos e definir preços base antes da aprovação no Backoffice.
- **Disponibilidade por calendário de datas:** Atualmente a disponibilidade de quartos/apartamentos é controlada através de stock dinâmico com reposição automática em caso de rejeição; numa versão de produção, seria desejável complementar esse controlo com verificação de sobreposição de datas (`DataCheckIn` / `DataCheckOut`) por unidade de alojamento.
- **Testes automatizados e pagamentos reais:** A validação foi efetuada através de testes manuais estruturados (Swagger, Backoffice, Web e MAUI); como trabalho futuro, seria benéfico adicionar testes unitários e de integração automatizados (xUnit) e substituir a simulação de pagamento por um gateway externo real (ex.: Stripe / MB Way).

### Conclusão

O desenvolvimento da plataforma **MyHotels** permitiu consolidar de forma prática os principais pilares do ecossistema **.NET 8** para aplicações distribuídas: modelação relacional com Entity Framework Core e LINQ, gestão de identidade e autorização com Identity Core e JWT, construção de APIs RESTful testáveis com Swagger e Dev Tunnel, e desenvolvimento de interfaces reutilizáveis para Web e dispositivos nativos através de Blazor, .NET MAUI e Razor Class Libraries. O resultado final constitui uma prova de conceito sólida, consistente e pronta a ser demonstrada em todas as plataformas alvo.
