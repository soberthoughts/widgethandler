#  Architettura Dettagliata per Gestione Configurazioni Clienti senza Rebuild

Questo documento descrive una **soluzione architetturale completa** per gestire diverse configurazioni per ciascun cliente in un’applicazione web basata su **Blazor** (front-end) e **.NET / SQL Server** (back-end), con l’obiettivo di **evitare la necessità di ricompilare** la soluzione ogni volta che un cliente richiede modifiche o personalizzazioni.

---

##  Obiettivo e Contesto

Molti clienti richiedono un set personalizzato di funzionalità, schermate o parametri.  
Ricompilare l’applicazione per ogni richiesta è costoso e soggetto a errori.  

🎯 **Obiettivo:** creare un sistema **multi-tenant** dove ogni cliente (*tenant*) dispone di una configurazione caricata **a runtime**, mantenendo un’unica codebase e un unico deploy.

---

##  Catalogo dei Componenti (Widget Catalog)

Ogni componente Blazor (es. grafico, pannello, tabella) è registrato in un **catalogo** con una **chiave univoca** (`WidgetKey`).  

Questa mappa consente di **istanziarli dinamicamente** in base alle configurazioni provenienti dal database.

Esempio:

| WidgetKey | TipoComponente                    | Descrizione               |
|------------|-----------------------------------|----------------------------|
| `chart.sales` | `Components.ChartSales`          | Grafico vendite            |
| `panel.summary` | `Components.SummaryPanel`       | Pannello di riepilogo      |

---

##  Struttura del Database

Le seguenti tabelle permettono di definire la relazione tra clienti e configurazioni:

| Tabella | Descrizione |
|----------|--------------|
| **Tenant** | Identifica il cliente |
| **Page** | Definisce una pagina logica dell’app |
| **TenantPageWidget** | Mappa i componenti attivi su ogni pagina per tenant |
| **WidgetCatalog** | Lista whitelisted dei componenti disponibili |

Campo importante:

```sql
ParamsJson NVARCHAR(MAX)
```
👉 Contiene configurazioni specifiche (es. colore, titolo, parametri di query) per il widget.

---

##  Rendering Dinamico in Blazor

Un componente generico legge dal database i **widget da visualizzare** e li renderizza dinamicamente tramite:

```razor
<DynamicComponent Type="widgetType" Parameters="widgetParams" />
```

I tipi sono risolti tramite il `WidgetCatalog`, garantendo sicurezza e controllo centralizzato.

---

##  Feature Gate e Controllo Lato API

Per gestire la logica lato server, si introduce un servizio:

```csharp
public interface IFeatureGate
{
    bool IsEnabled(string tenantId, string featureKey);
}
```

- Usabile come **attributo su controller API**
- Permette di **abilitare/disabilitare** funzioni specifiche per tenant  
- Supporta caching e controlli runtime

Esempio:

```csharp
[FeatureGate("ExportToExcel")]
public IActionResult Export() { ... }
```

---

##  Pannello Amministrativo

Un **pannello di amministrazione** consente di:

- Gestire layout e visibilità dei componenti  
- Aggiornare parametri JSON  
- Applicare modifiche in tempo reale (senza deploy)

⚙️ Le modifiche vengono scritte nel database e, al salvataggio, invalidano la cache del tenant.

---

##  Caching e Invalidazione

Per migliorare le performance:

- Configurazioni cache-ate in **IMemoryCache** o **Redis**
- Alla modifica layout/feature → **cache invalidata**
- In scenari distribuiti, si può usare un **canale Redis Pub/Sub** per la sincronizzazione tra nodi

---

##  Sicurezza e Governance

🔐 **Regole principali:**

- Ogni `WidgetKey` deve esistere in `WidgetCatalog` (**whitelist**)  
- Non è permesso istanziare **tipi arbitrari** dal database  
- Lato API, tutte le funzionalità devono passare da **FeatureGate**  
- Ogni caricamento dinamico deve essere **loggato** per audit/debug  

---

##  Vantaggi della Soluzione

✅ Nessun rebuild o deploy per modifiche clienti  
✅ Gestione centralizzata e runtime delle funzionalità  
✅ Elevata riusabilità di codice e componenti  
✅ Configurazioni per-tenant gestite da DB o pannello  
✅ Scalabilità e compatibilità cloud (Azure, AWS, Docker)

---

##  Roadmap di Implementazione

| Fase | Descrizione |
|------|--------------|
| **Fase 1** | Creazione tabelle e struttura dati base |
| **Fase 2** | Implementazione `WidgetCatalog` e primi componenti dinamici |
| **Fase 3** | Componente Blazor per rendering dinamico (`DynamicComponent`) |
| **Fase 4** | Servizio `FeatureGate` per controlli logici/API |
| **Fase 5** | Creazione pannello admin per layout e parametri |
| **Fase 6** | Aggiunta caching, invalidazione e log di audit |
| **Fase 7** | Testing multi-tenant e rollout progressivo ai clienti |

---

##  Tecnologie Chiave

- **Frontend:** Blazor WebAssembly / Server  
- **Backend:** .NET 8, ASP.NET Core, C#  
- **Database:** SQL Server  
- **Cache:** IMemoryCache / Redis  
- **Deploy:** Docker / Azure App Service  

---

##  Esempio di Flusso

1. L’utente accede → tenant identificato da dominio o claim JWT  
2. Il sistema carica la configurazione del tenant dal DB o cache  
3. I widget vengono renderizzati dinamicamente  
4. Le API rispettano i `FeatureGate` attivi  
5. Gli admin modificano configurazioni via pannello → cache invalidata

---

##  Conclusione

Questa architettura permette di:
- **personalizzare dinamicamente** l’esperienza utente per ogni cliente  
- **ridurre i costi operativi** eliminando i rebuild  
- **aumentare la scalabilità** e la manutenibilità del sistema  
