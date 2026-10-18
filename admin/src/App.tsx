import { Navigate, Route, Routes } from "react-router-dom";
import Layout from "./components/Layout";
import Economy from "./pages/Economy";
import Gold from "./pages/Gold";
import LevelDetail from "./pages/LevelDetail";
import Levels from "./pages/Levels";
import Overview from "./pages/Overview";
import PlayerDetail from "./pages/PlayerDetail";
import Players from "./pages/Players";
import Roguelike from "./pages/Roguelike";

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route path="/" element={<Navigate to="/overview" replace />} />
        <Route path="/overview" element={<Overview />} />
        <Route path="/levels" element={<Levels />} />
        <Route path="/levels/:chapter/:level" element={<LevelDetail />} />
        <Route path="/players" element={<Players />} />
        <Route path="/players/:steamId" element={<PlayerDetail />} />
        <Route path="/gold" element={<Gold />} />
        <Route path="/economy" element={<Economy />} />
        <Route path="/roguelike" element={<Roguelike />} />
      </Route>
    </Routes>
  );
}
