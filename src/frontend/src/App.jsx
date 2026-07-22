import { useState, useEffect } from 'react'
import { PieChart, Pie, Cell, Tooltip, Legend, ResponsiveContainer } from 'recharts'
import './App.css'

const CLIENT_ID = "CLI-12345";

// 👇 ATENÇÃO: URLs oficiais de produção na Azure!
const ORDER_API_URL = "https://orderservice-xp-furini.azurewebsites.net/api/orders";
const PORTFOLIO_API_URL = "https://portfolioservice-xp-furini.azurewebsites.net/api/portfolio";

const COLORS = ['#0088FE', '#00C49F', '#FFBB28', '#FF8042', '#8884d8'];

function App() {
  const [portfolio, setPortfolio] = useState({ balance: 0, positions: [] });
  const [form, setForm] = useState({ ticker: 'PETR4', side: 'BUY', quantity: 100, price: 35.50 });
  const [loading, setLoading] = useState(false);

  // Polling: Busca a carteira a cada 3 segundos
  useEffect(() => {
    const fetchPortfolio = async () => {
      try {
        const res = await fetch(`${PORTFOLIO_API_URL}/${CLIENT_ID}`);
        if (res.ok) {
          const data = await res.json();
          setPortfolio(data);
        }
      } catch (error) {
        console.error("Erro ao buscar carteira:", error);
      }
    };

    fetchPortfolio(); 
    const interval = setInterval(fetchPortfolio, 3000); 
    return () => clearInterval(interval);
  }, []);

  const handleSubmit = async (e) => {
    e.preventDefault();
    setLoading(true);
    try {
      await fetch(ORDER_API_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({
          clientId: CLIENT_ID,
          ticker: form.ticker,
          side: form.side,
          quantity: Number(form.quantity),
          price: Number(form.price)
        })
      });
    } catch (error) {
      alert('Erro ao enviar ordem.');
    }
    setLoading(false);
  };

  const chartData = portfolio.positions.map(p => ({
    name: p.ticker,
    value: p.quantity
  }));

  return (
    <div className="dashboard">
      <header>
        <h1>Simulador de Execução</h1>
        <div className="account-info">
          <span>Cliente: {CLIENT_ID}</span>
          <span className="balance">
            Saldo: {new Intl.NumberFormat('pt-BR', { style: 'currency', currency: 'BRL' }).format(portfolio.balance)}
          </span>
        </div>
      </header>

      <main className="content">
        <section className="boleta-card">
          <h2>Boleta de Ordem</h2>
          <form onSubmit={handleSubmit}>
            <div className="form-group">
              <label>Ativo (Ticker)</label>
              <input type="text" value={form.ticker} onChange={e => setForm({...form, ticker: e.target.value.toUpperCase()})} />
            </div>
            <div className="form-group">
              <label>Operação</label>
              <select value={form.side} onChange={e => setForm({...form, side: e.target.value})}>
                <option value="BUY">Compra</option>
                <option value="SELL">Venda</option>
              </select>
            </div>
            <div className="form-group">
              <label>Quantidade</label>
              <input type="number" value={form.quantity} onChange={e => setForm({...form, quantity: e.target.value})} />
            </div>
            <div className="form-group">
              <label>Preço (R$)</label>
              <input type="number" step="0.01" value={form.price} onChange={e => setForm({...form, price: e.target.value})} />
            </div>
            <button type="submit" disabled={loading} className={form.side === 'BUY' ? 'btn-buy' : 'btn-sell'}>
              {loading ? 'Enviando...' : 'Enviar Ordem'}
            </button>
          </form>
        </section>

        <section className="portfolio-card">
          <h2>Sua Carteira de Ações</h2>
          {portfolio.positions.length === 0 ? (
            <p>Você ainda não possui ativos na custódia.</p>
          ) : (
            <div className="portfolio-content">
              <ul className="position-list">
                {portfolio.positions.map((pos, idx) => (
                  <li key={idx}><strong>{pos.ticker}</strong>: {pos.quantity} cotas</li>
                ))}
              </ul>
              
              <div className="chart-container">
                <ResponsiveContainer width="100%" height={200}>
                  <PieChart>
                    <Pie data={chartData} dataKey="value" nameKey="name" cx="50%" cy="50%" outerRadius={60} label>
                      {chartData.map((entry, index) => (
                        <Cell key={`cell-${index}`} fill={COLORS[index % COLORS.length]} />
                      ))}
                    </Pie>
                    <Tooltip />
                    <Legend />
                  </PieChart>
                </ResponsiveContainer>
              </div>
            </div>
          )}
        </section>
      </main>
    </div>
  )
}

export default App