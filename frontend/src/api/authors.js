import { usersApi } from './client';

/**
 * Загружает авторов одним запросом вместо N обращений к /users/{id}.
 * Возвращает объект id -> пользователь (или null, если автор не найден).
 */
export async function fetchAuthors(ids, currentUser) {
  const authors = {};
  const missing = new Set();

  for (const id of ids) {
    if (!id || id in authors || missing.has(id)) continue;

    if (currentUser?.id === id) {
      authors[id] = currentUser;
      continue;
    }

    missing.add(id);
  }

  if (missing.size === 0) return authors;

  try {
    const { data } = await usersApi.get('/users/batch', {
      params: { ids: [...missing].join(',') },
    });

    for (const user of data) {
      authors[user.id] = user;
    }
  } catch {
    // Если пакетный эндпоинт недоступен, карточки просто останутся без имени.
  }

  for (const id of missing) {
    if (!(id in authors)) authors[id] = null;
  }

  return authors;
}
