import { useCallback, useEffect, useState } from 'react';
import AuthPage from './pages/AuthPage';
import ProfilePage from './pages/ProfilePage';
import FeedPage from './pages/FeedPage';
import FriendsPage from './pages/FriendsPage';
import NotificationsPage from './pages/NotificationsPage';
import ChatPage from './pages/ChatPage';
import Layout from './components/Layout';
import { getErrorMessage, tokenStorage, UNAUTHORIZED_EVENT, usersApi } from './api/client';
import './App.css';

// Корневой компонент: решает, показать вход или основной интерфейс.
function App() {
  // Токен авторизации, при старте берём сохранённый.
  const [token, setToken] = useState(() => tokenStorage.get());
  const [user, setUser] = useState(null);
  const [view, setView] = useState('profile');
  const [unreadCount, setUnreadCount] = useState(0);
  const [isLoading, setIsLoading] = useState(() => Boolean(tokenStorage.get()));
  const [isRefreshing, setIsRefreshing] = useState(false);
  const [error, setError] = useState('');

  // Сбрасывает сессию: очищает токен и данные пользователя.
  const handleLogout = useCallback(() => {
    tokenStorage.clear();
    setToken(null);
    setUser(null);
    setView('profile');
    setUnreadCount(0);
  }, []);

  // Ловит событие неавторизованного ответа и разлогинивает.
  useEffect(() => {
    window.addEventListener(UNAUTHORIZED_EVENT, handleLogout);
    return () => window.removeEventListener(UNAUTHORIZED_EVENT, handleLogout);
  }, [handleLogout]);

  // Запрашивает профиль текущего пользователя с сервера.
  const fetchProfile = useCallback(async () => {
    const { data } = await usersApi.get('/users/profile');
    return data;
  }, []);

  // Загружает профиль при старте, показывая индикатор загрузки.
  const loadProfile = useCallback(async () => {
    setIsLoading(true);
    setError('');

    try {
      setUser(await fetchProfile());
    } catch (err) {
      // Токен недействителен — выходим из аккаунта.
      if (err.response?.status === 401) {
        handleLogout();
      } else {
        setError(getErrorMessage(err, 'Не удалось загрузить профиль'));
      }
    } finally {
      setIsLoading(false);
    }
  }, [fetchProfile, handleLogout]);

  // Обновляет профиль без общего индикатора загрузки.
  const refreshProfile = useCallback(async () => {
    setIsRefreshing(true);

    try {
      setUser(await fetchProfile());
    } catch (err) {
      if (err.response?.status === 401) handleLogout();
    } finally {
      setIsRefreshing(false);
    }
  }, [fetchProfile, handleLogout]);

  // Пересчитывает число непрочитанных заявок в друзья.
  const refreshUnread = useCallback(async () => {
    try {
      const { data } = await usersApi.get('/users/me/friend-requests');
      setUnreadCount(data.filter((request) => !request.isRead).length);
    } catch (err) {
      if (err.response?.status === 401) handleLogout();
    }
  }, [handleLogout]);

  // После появления токена подгружает профиль и счётчик заявок.
  useEffect(() => {
    if (token) {
      loadProfile();
      refreshUnread();
    }
  }, [token, loadProfile, refreshUnread]);

  // Обновляет данные после действий с друзьями и заявками.
  const handleSocialChanged = useCallback(() => {
    refreshUnread();
    refreshProfile();
  }, [refreshUnread, refreshProfile]);

  // Сохраняет токен после успешного входа.
  const handleAuthorized = (newToken) => {
    tokenStorage.save(newToken);
    setUser(null);
    setToken(newToken);
  };

  // Без токена показываем экран входа.
  if (!token) {
    return <AuthPage onAuthorized={handleAuthorized} />;
  }

  // Профиль не загрузился — показываем ошибку с повтором.
  if (error && !user) {
    return (
      <div className="centered-screen">
        <div className="message error">{error}</div>
        <div className="screen-actions">
          <button type="button" className="btn-primary" onClick={loadProfile}>
            Повторить
          </button>
          <button type="button" className="btn-link" onClick={handleLogout}>
            Выйти
          </button>
        </div>
      </div>
    );
  }

  // Пока профиль грузится — показываем экран загрузки.
  if (isLoading || !user) {
    return (
      <div className="centered-screen">
        <div className="loader" />
        <p>Загружаем профиль...</p>
      </div>
    );
  }

  return (
    <Layout
      user={user}
      activeView={view}
      onNavigate={setView}
      onLogout={handleLogout}
      friendsCount={user.friendsCount ?? 0}
      unreadCount={unreadCount}
    >
      {view === 'profile' && (
        <ProfilePage
          user={user}
          onRefresh={refreshProfile}
          onUnauthorized={handleLogout}
          refreshing={isRefreshing}
        />
      )}

      {view === 'feed' && (
        <FeedPage currentUser={user} onUnauthorized={handleLogout} />
      )}

      {view === 'friends' && (
        <FriendsPage onFriendsChanged={refreshProfile} onUnauthorized={handleLogout} />
      )}

      {view === 'notifications' && (
        <NotificationsPage onChanged={handleSocialChanged} onUnauthorized={handleLogout} />
      )}

      {view === 'chat' && <ChatPage currentUser={user} onUnauthorized={handleLogout} />}
    </Layout>
  );
}

export default App;
