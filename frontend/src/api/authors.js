import { usersApi } from './client';

/**
 * Загружает авторов одним запросом вместо N обращений к /users/{id}.
 * Возвращает объект id -> пользователь (или null, если автор не найден).
 */
export async function fetchAuthors(ids, currentUser) {
  const authors = {};
  const missing = new Set();

  for (const id of ids) {
    // Пропускаем пустые id и тех, кого уже нашли или запросили.
    if (!id || id in authors || missing.has(id)) continue;

    // Текущего пользователя берём из памяти, без запроса к серверу.
    if (currentUser?.id === id) {
      authors[id] = currentUser;
      continue;
    }

    missing.add(id);
  }

  // Если все авторы уже известны, лишний запрос не нужен.
  if (missing.size === 0) return authors;

  try {
    const { data } = await usersApi.get('/users/batch', {
      params: { ids: [...missing].join(',') },
    });

    // Раскладываем полученных пользователей по id для быстрого доступа.
    for (const user of data) {
      authors[user.id] = user;
    }
  } catch {
    // Если пакетный эндпоинт недоступен, карточки просто останутся без имени.
  }

  // Не найденных авторов помечаем null, чтобы не запрашивать их повторно.
  for (const id of missing) {
    if (!(id in authors)) authors[id] = null;
  }

  return authors;
}
