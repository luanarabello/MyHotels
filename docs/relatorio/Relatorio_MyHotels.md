# Relatório do Trabalho Prático — MyHotels

**Unidade Curricular:** Programação Web (2026/2027 — 1º Semestre)  
**Instituição:** Instituto Superior de Engenharia de Coimbra (ISEC/IPC)  
**Autores:** *(Preencher com Nome Completo, Nº de Aluno, Ramo e Curso)*  

---

## 1. Introdução e Objetivos

O presente trabalho prático tem como objetivo o desenvolvimento da plataforma **MyHotels**, uma prova de conceito para a gestão e reserva de alojamentos (quartos e apartamentos) de uma cadeia de hotéis e aparthoteis, implementada com base no ecossistema **.NET 8** (ASP.NET Core Blazor Web, Blazor Hybrid / .NET MAUI, Razor Class Library, Web API RESTful, Entity Framework Core, ASP.NET Core Identity e JWT).

### Avaliação do Alcance dos Objetivos
*(A consolidar na fase final após integração dos módulos de Catálogo e Reservas/Autenticação e testes ponta-a-ponta.)*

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

*(Secção viva — atualizada a cada funcionalidade implementada.)*

1. **Unicidade de Hotel por Reserva:** Cada `Reserva` pode conter um ou mais alojamentos (e múltiplas unidades de cada), mas todos têm de pertencer a um único `Hotel` ou `Aparthotel`.
2. **Cálculo de Preço Final:** O `PrecoBase` é definido pelo fornecedor/gestor; o `PrecoFinal` apresentado ao cliente resulta da aplicação de uma percentagem de lucro (`PercentagemLucro`) no Backoffice (`PrecoBase * (1 + PercentagemLucro / 100)`), calculado em tempo real na interface e recalculado definitivamente no servidor antes de gravar.
3. **Alojamentos para Reserva vs. Só Listagem:** Apenas alojamentos cujo `ModoDisponibilizacao` tenha `ParaReserva = true`, estejam `Ativo = true`, `Disponivel = true` e com `Stock > 0` podem ser efetivamente reservados; os restantes aparecem no catálogo público apenas para consulta.
4. **Registo e Aprovação de Clientes:** Um novo utilizador registado no frontend público recebe o perfil `Cliente` no estado `Pendente`, só podendo passar a `Ativo` por ação de um `Funcionário` ou `Administrador` no Backoffice.
5. **Preservação de Histórico:** O `ItemReserva` guarda o `PrecoUnitario` no momento da reserva para que alterações futuras de preço não afetem reservas anteriores.
6. **Eliminação Segura e Integridade Referencial:** Registos com dependências não podem ser eliminados fisicamente (validado tanto na interface como no servidor):
   - **Hotéis** com alojamentos ou reservas associadas não podem ser apagados, oferecendo-se a inativação lógica (`Ativo = false`);
   - **Categorias** com subcategorias ou alojamentos associados não podem ser apagadas;
   - **Modos de Disponibilização** atribuídos a alojamentos não podem ser apagados;
   - **Alojamentos** já incluídos em reservas/vendas (`ItensReserva`) não podem ser apagados, oferecendo-se a inativação lógica (`Ativo = false`).
7. **Hierarquia, Ordem e Exclusividade de Categorias:**
   - A ordem de apresentação das categorias (`Ordem`) deve ser sempre maior ou igual a `1`.
   - Na edição de categorias, impede-se a definição da própria categoria ou de qualquer subcategoria descendente como `CategoriaPaiId` (prevenção de ciclos).
   - Na classificação `N:M` de alojamentos, não é permitido combinar categorias da árvore **Quartos** com categorias da árvore **Apartamentos** no mesmo alojamento, mantendo-se livres as restantes categorias (como **Comodidades**).
   - Ao filtrar alojamentos por uma categoria pai (ex.: *Quartos*), incluem-se automaticamente todos os alojamentos classificados nas suas subcategorias descendentes (ex.: *Quarto Standard* e *Suíte*).
8. **Gestão Segura de Imagens:** O carregamento de imagens valida a extensão (`.jpg`, `.jpeg`, `.png`, `.gif`, `.webp`), o tipo MIME (`image/*`) e o limite de 2 MB, gerando nomes únicos (`GUID`) em `wwwroot/img/` para evitar colisões e *path traversal*, e removendo ficheiros órfãos ou substituídos apenas após confirmação na base de dados.

---

## 5. Completude das Funcionalidades Implementadas

### 5.1 Backoffice (`MyHotels` — Módulo Catálogo)
- **Layout, Navegação e Serviço de Imagens (`Components/Layout/`, `Home.razor`, `Sobre.razor`, `Services/ImagemService.cs`):**
  - Adaptação do `MainLayout` e `NavMenu` com identidade visual MyHotels e secção **Catálogo** protegida com `<AuthorizeView Roles="Administrador,Funcionario">`.
  - Página inicial `Home.razor` com painel resumo de indicadores em tempo real (contagens de Hotéis, Categorias, Modos de Disponibilização e Alojamentos) e página institucional `Sobre.razor` (`/sobre`).
  - Criação de `ImagemService` (upload validado até 2 MB, geração de nomes únicos, eliminação segura e *fallback* `wwwroot/img/placeholder.svg`) e configuração de localização `pt-PT` (`UseRequestLocalization`) em `Program.cs`.
- **CRUD de Hotéis e Aparthoteis (`Components/Pages/HotelPages/` — `/hoteis`):**
  - Listagem com pesquisa por nome/localização e filtros por tipo (`Hotel`/`Aparthotel`) e estado (`Ativos`/`Inativos`), criação, edição, detalhes (com tabela de alojamentos associados), upload/remoção de imagem, ativação/inativação rápida na listagem e bloqueio de eliminação se existirem alojamentos ou reservas (oferecendo inativação lógica).
- **CRUD de Categorias e Subcategorias (`Components/Pages/CategoriaPages/` — `/categorias`):**
  - Listagem hierárquica com filtros por texto, nível (principais/subcategorias) e categoria pai; suporte completo a `CategoriaPaiId`; validação `Ordem >= 1`; prevenção de ciclos na edição; upload de imagem; bloqueio de eliminação se existirem subcategorias ou alojamentos associados.
- **CRUD de Modos de Disponibilização (`Components/Pages/ModoDispPages/` — `/modos-disponibilizacao`):**
  - Gestão de modalidades com controlo `ParaReserva` (`Para Reserva` vs. `Apenas Listagem`), alternância rápida na listagem, filtros por finalidade, detalhes com alojamentos associados e bloqueio de eliminação se estiverem atribuídos a alojamentos.
- **CRUD de Alojamentos (`Components/Pages/AlojamentoPages/` — `/alojamentos`):**
  - Listagem com `QuickGrid` (ordenação por colunas, paginação configurável 5/10/20 itens, layout responsivo sem scroll horizontal), filtros combináveis (pesquisa, Hotel, Categoria hierárquica incluindo subcategorias, Modo de Disponibilização e Estado/Stock), ajuste rápido de stock (`−`/`+`) e ativação/inativação direta.
  - Formulários de criação e edição com seleção múltipla `N:M` de categorias agrupadas por categoria pai (com exclusividade **Quartos** ↔ **Apartamentos**), cálculo em tempo real e recálculo no servidor de `PrecoFinal = PrecoBase + % Lucro`, associação opcional a `Fornecedor`, upload/pré-visualização de imagem e proteção de eliminação quando já existem vendas/reservas (`ItensReserva`).
  - Todas as páginas de gestão protegidas com `[Authorize(Roles = "Administrador,Funcionario")]`.

### 5.2 API RESTful (`RESTfulAPI` — Módulo Catálogo)
- **Repositórios (`RESTfulAPI/Repositories/`):** Implementação de `IHotelRepository`/`HotelRepository`, `ICategoriaRepository`/`CategoriaRepository` e `IAlojamentoRepository`/`AlojamentoRepository` com EF Core (`AppDbContext` e `AsNoTracking()`).
- **Controllers Públicos (`RESTfulAPI/Controllers/`):**
  - `HotelsController`: `GET /api/hotels` (filtros opcionais por `localizacao`, `estrelas`, `tipo`) e `GET /api/hotels/{id}`.
  - `CategoriasController`: `GET /api/categorias` (com parâmetro `apenasPrincipais` e ordenação por `Ordem`) e `GET /api/categorias/{id}`.
  - `AlojamentosController`: `GET /api/alojamentos` (filtros por `hotelId`, `categoriaId` hierárquico com subcategorias, `estrelas` e `localizacao`), `GET /api/alojamentos/{id}` e `GET /api/alojamentos/destaque` (seleção aleatória com prioridade a alojamentos disponíveis para reserva).
- **Serviço de Imagens Estáticas via API (`RESTfulAPI/Program.cs`):** Exposição da pasta `MyHotels/wwwroot/img/` na rota `/img` da API para que tanto `MyHotelsWeb` como `MyHotelsMAUI` (Windows e Android via Dev Tunnel) apresentem as imagens reais carregadas no Backoffice.

### 5.3 Frontend Partilhado (`RCLMyHotels` — Catálogo & UI Única)
- **Serviço de Catálogo (`RCLMyHotels/Data/Services/CatalogoService.cs`):** Implementação de `ICatalogoService` via `HttpClient`, consumindo os endpoints de catálogo da `RESTfulAPI`, com tratamento seguro de erros de rede/HTTP e normalização automática dos caminhos relativos de imagens (`img/...`) para o endereço base da API.
- **Folha de Estilos Única (`RCLMyHotels/wwwroot/app.css`) & Placeholder (`wwwroot/img/placeholder.svg`):** CSS único partilhado entre `MyHotelsWeb` e `MyHotelsMAUI`, seguindo o template obrigatório do enunciado (frisos deslizantes horizontais responsivos, cartões uniformes, destaque aleatório e página de detalhe).
- **Página Inicial (`RCLMyHotels/Pages/Home.razor` — `/` e `/catalogo`):**
  - Filtros rápidos por localização e estrelas no cabeçalho.
  - **3 Frisos Deslizantes (Sliders):** (1) *Hotéis & Aparthoteis*, (2) *Categorias* com sub-friso dinâmico de *Subcategorias* e (3) *Alojamentos* com preço final, disponibilidade, acesso rápido a detalhes e botão *Reservar*.
  - Secção **"A nossa sugestão"** com alojamento em **destaque aleatório** e botão para gerar nova sugestão.
- **Página de Detalhes (`RCLMyHotels/Pages/AlojamentoDetalhes.razor` — `/alojamento/{id}`):** Apresenta características completas, hotel, modalidade (`ParaReserva` vs. `Apenas Listagem`), categorias, preço final, disponibilidade/stock, seletor de quantidade e botão **"Reservar"** integrado com `ICarrinhoService` (incluindo tratamento visual da regra de 1 único hotel por reserva).

*(Módulos de Utilizadores, Reservas, Autenticação JWT, Carrinho, Checkout e Hospedeiros da Pessoa B a integrar no merge final.)*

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
- **Frisos deslizantes (sliders) multiplataforma sem JavaScript externo:** Implementaram-se os frisos horizontais na `RCLMyHotels` combinando CSS `scroll-snap` responsivo com controlo de navegação em C# (setas `‹`/`›`), garantindo comportamento consistente em Blazor Web e Blazor Hybrid (.NET MAUI).

---

## 8. Análise Autocrítica e Conclusão

*(A preencher na fase final do projeto.)*
