import { search } from "./ai.js";
self.onmessage = ({ data }) => {
  const { id, fen, keys, level } = data;
  self.postMessage({ id, ...search(fen, keys, level) });
};
