import axios from 'axios';

// Адреса микросервисов; при необходимости переопределяются через .env.
export const API_URL = import.meta.env.VITE_API_URL || 'http://localhost:5143/api';
export const USERS_API_URL = import.meta.env.VITE_USERS_API_URL || 'http://localhost:5260/api';
export const CHAT_API_URL = import.meta.env.VITE_CHAT_API_URL || 'http://localhost:5281/api';
export const CHAT_HUB_URL = import.meta.env.VITE_CHAT_HUB_URL || 'http://localhost:5281/hubs/chat';
export const CONTENT_API_URL = import.meta.env.VITE_CONTENT_API_URL || 'http://localhost:5119/api';

// Корень сервиса пользователей: нужен для сборки полных ссылок на аватары.
export const USERS_ORIGIN = USERS_API_URL.replace(/\/api\/?$/, '');

// Превращает относительный путь аватара в полный URL сервиса пользователей.
export function resolveAvatarUrl(url) {
  if (!url) return '';
  return url.startsWith('/') ? `${USERS_ORIGIN}${url}` : url;
}

// Хранилище токена авторизации в localStorage.
export const tokenStorage = {
  get: () => localStorage.getItem('token'),
  save: (token) => localStorage.setItem('token', token),
  clear: () => localStorage.removeItem('token'),
};

// Подставляет токен в заголовок Authorization, если он есть.
function addAuthHeader(config) {
  const token = tokenStorage.get();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
}

// Событие, которым сообщаем приложению об истёкшей сессии.
export const UNAUTHORIZED_EVENT = 'vkclone:unauthorized';

// Добавляет к axios-экземпляру общие перехватчики запросов и ответов.
function addInterceptors(instance) {
  instance.interceptors.request.use(addAuthHeader);
  instance.interceptors.response.use(
    (response) => response,
    (error) => {
      const url = error.config?.url ?? '';

      // Неверный пароль при входе — это не истёкшая сессия.
      if (error.response?.status === 401 && !url.includes('/auth/login')) {
        window.dispatchEvent(new Event(UNAUTHORIZED_EVENT));
      }

      return Promise.reject(error);
    },
  );
}

// Клиент основного API.
export const api = axios.create({ baseURL: API_URL });
addInterceptors(api);

// Клиент сервиса пользователей.
export const usersApi = axios.create({ baseURL: USERS_API_URL });
addInterceptors(usersApi);

// Клиент сервиса чата.
export const chatApi = axios.create({ baseURL: CHAT_API_URL });
addInterceptors(chatApi);

// Клиент сервиса контента (посты, комментарии).
export const contentApi = axios.create({ baseURL: CONTENT_API_URL });
addInterceptors(contentApi);

// Достаёт текст ошибки из ответа сервера или подставляет запасной вариант.
export function getErrorMessage(error, fallback = 'Что-то пошло не так') {
  const data = error?.response?.data;
  return data?.detail || data?.message || error?.message || fallback;
}
