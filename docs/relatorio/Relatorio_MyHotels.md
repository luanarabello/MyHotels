# Relatório do Trabalho Prático — MyHotels

**Unidade Curricular:** Programação Web (2026/2027 — 1º Semestre)  
**Instituição:** Instituto Superior de Engenharia de Coimbra (ISEC/IPC)  
**Autores:** *(Preencher com Nome Completo, Nº de Aluno, Ramo e Curso)*  

---

## 1. Introdução e Objetivos

O presente trabalho prático tem como objetivo o desenvolvimento da plataforma **MyHotels**, uma prova de conceito para a gestão e reserva de alojamentos (quartos e apartamentos) de uma cadeia de hotéis e aparthoteis, implementada com base no ecossistema **.NET 8** (ASP.NET Core Blazor Web, Blazor Hybrid / .NET MAUI, Razor Class Library, Web API RESTful, Entity Framework Core, ASP.NET Core Identity e JWT).

### Avaliação do Alcance dos Objetivos
*(A consolidar na fase final após testes ponta-a-ponta em todas as plataformas.)*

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
- **Folha de Estilos Única (`wwwroot/app.css`) & Placeholder (`wwwroot/img/placeholder.svg`):** CSS único partilhado por Web e MAUI seguindo o template obrigatório da Secção 6 do enunciado (barra de navegação horizontal no topo, friso superior azul, friso de categorias/subcategorias, palco creme `#faefe0` com friso central de alojamentos + bolinhas indicadoras e rodapé *"A nossa sugestão"*).
- **Serviços (`Data/Services/`):**
  - `CatalogoService` (`ICatalogoService`): consome os endpoints públicos de catálogo da API via `HttpClient` com normalização automática das URLs de imagens.
  - `IArmazenamentoLocal`, `JwtAuthStateProvider` e `AuthService`: descodificação e validação de expiração do JWT e comunicação com `/api/auth/*`.
  - `CarrinhoService` (`ICarrinhoService`) e `ReservaService` (`IReservaService`): carrinho reativo (`OnChange`), bloqueio de mistura de hotéis, persistência local e envio autenticado (`Bearer`) para `/api/reservas`.
- **Páginas Públicas & Menu Partilhado (`Pages/` & `Shared/NavMenu.razor`):**
  - `Home.razor` (`/` e `/catalogo`): 3 frisos deslizantes (*Hotéis & Aparthoteis*, *Categorias/Subcategorias*, *Alojamentos*), filtros rápidos (localização/estrelas) e destaque aleatório *"A nossa sugestão"*.
  - `AlojamentoDetalhes.razor` (`/alojamento/{id}`): características completas, hotel, modalidade, preço final, disponibilidade/stock, seletor de quantidade e botão **"Reservar"** integrado com `ICarrinhoService`.
  - `Login.razor` (`/login`), `Registo.razor` (`/registo`), `Carrinho.razor` (`/carrinho`), `Checkout.razor` (`/checkout`) e `MinhasReservas.razor` (`/minhas-reservas`).
  - `Shared/NavMenu.razor`: menu único com contador reativo do carrinho e `<AuthorizeView>`.

### 5.4 Aplicações Hospedeiras (`MyHotelsWeb` e `MyHotelsMAUI`)
- **`MyHotelsWeb` (Blazor Web Interactive Server):** `ArmazenamentoNavegador` (`ProtectedLocalStorage`), `Api:BaseUrl` em `appsettings.json`, `prerender: false` em `App.razor`, registo DI `AddScoped` (`IAuthService`, `ICarrinhoService`, `IReservaService`, `ICatalogoService`), `<CascadingAuthenticationState>` + `<AuthorizeRouteView>` e descoberta de rotas da `RCLMyHotels` (`AdditionalAssemblies`).
- **`MyHotelsMAUI` (Blazor Hybrid — Windows/Android):** `ArmazenamentoMaui` (`SecureStorage.Default` com *fallback* para `Preferences.Default`), `ApiBaseUrl` (Windows `localhost` / Android Dev Tunnel), registo DI `AddSingleton` (incluindo `ICatalogoService`), `<CascadingAuthenticationState>` e `AdditionalAssemblies` em `Routes.razor`.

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
- **Pasta `Services/` excluída da compilação em `MyHotels.csproj`:** O ficheiro de projeto continha regras `<Compile Remove="Services\**" />` que impediam a compilação do `ImagemService`. Removendo esse bloco e registando o serviço em `Program.cs`, o upload e gestão de imagens ficou totalmente operacional.
- **Compatibilidade com Bootstrap 5.1.0 e eliminação de scroll horizontal no `QuickGrid`:** O template Blazor inclui Bootstrap v5.1.0, no qual classes introduzidas no Bootstrap 5.3 (como `bg-*-subtle` e `text-*-emphasis`) não existem, deixando alguns badges com texto branco invisível. Substituíram-se todos os badges por classes nativas do Bootstrap 5.1 (`bg-info text-dark`, `bg-light text-dark border`, `bg-primary`, `bg-danger`) e compactou-se a grelha `QuickGrid` de Alojamentos de 11 para 6 colunas estruturadas, eliminando o scroll horizontal.
- **Filtragem hierárquica e prevenção de ciclos em Categorias:** Para garantir que filtrar por uma categoria pai (ex.: *Quartos*) devolvesse alojamentos classificados em subcategorias (*Quarto Standard*, *Suíte*), implementou-se uma recolha iterativa dos descendentes (tanto no Backoffice como no `AlojamentoRepository` da API) e bloqueou-se a seleção de descendentes como categoria pai na edição.
- **Partilha de imagens do Backoffice para Web e MAUI (incluindo Android via Dev Tunnel):** Como as imagens são carregadas no Backoffice (`MyHotels/wwwroot/img/`), configurou-se a `RESTfulAPI` para servir essa pasta em `/img` via `PhysicalFileProvider`, e o `CatalogoService` normaliza automaticamente os caminhos relativos com o `BaseAddress` do `HttpClient`, funcionando de forma transparente em Web, Windows e Android.
- **Frisos deslizantes (sliders) e layout fiel ao template obrigatório sem JavaScript externo:** Implementaram-se o layout de barra superior horizontal e os frisos deslizantes na `RCLMyHotels` combinando CSS `scroll-snap` responsivo com controlo de navegação em C# (setas `‹`/`›` e bolinhas indicadoras), garantindo comportamento consistente em Blazor Web e Blazor Hybrid (.NET MAUI).
- **Eliminação do problema N+1 na listagem de utilizadores e perfis:** Em vez de invocar `UserManager.GetRolesAsync` dentro de um ciclo sobre cada utilizador (`N+1` idas à base de dados), carregaram-se todos os utilizadores e respetivos papéis em apenas **2 consultas fixas** (`Users` com `.AsNoTracking()` e um `join` entre `UserRoles` e `Roles` indexado num `Dictionary` em memória).
- **Gestão do ciclo de vida do `DbContext`/`UserManager` e parâmetros `?id=` em Blazor Server:** Para evitar concorrência e instâncias de longa duração em componentes interativos, recorreu-se a `IDbContextFactory<ApplicationDbContext>` e `IServiceScopeFactory` para escopos curtos por operação, bem como `OnParametersSetAsync` com guarda de identificador (`idCarregado`) nas páginas com query string `?id=`.
- **Partilha de autenticação JWT e persistência entre Web e MAUI na `RCLMyHotels`:** Como o armazenamento local difere entre browser e dispositivos nativos, criou-se o contrato `IArmazenamentoLocal` na RCL e adicionou-se o pacote multiplataforma `Microsoft.AspNetCore.Components.Authorization`, garantindo 100% de reutilização dos serviços `JwtAuthStateProvider`, `AuthService`, `CarrinhoService` e `ReservaService` em Web, Windows e Android.

---

## 8. Análise Autocrítica e Conclusão

*(A preencher na fase final do projeto.)*
