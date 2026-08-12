import { BrowserRouter } from 'react-router-dom';
import { createRoot } from 'react-dom/client';
import { AppRoutes } from './App';
import './style.css';

createRoot(document.getElementById('app')!).render(
  <BrowserRouter>
    <AppRoutes />
  </BrowserRouter>,
);
