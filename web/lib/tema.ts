// Tema claro (padrão) ou escuro, escolhido pelo usuário e guardado no aparelho.

export const CHAVE_DO_TEMA = "bolao-tema";
export const COR_DA_BARRA = { claro: "#f6f2e8", escuro: "#0f1411" } as const;

/** Roda antes de pintar a página, para não piscar o tema errado. */
export const SCRIPT_DO_TEMA = `(function(){try{var e=localStorage.getItem("${CHAVE_DO_TEMA}")==="escuro";document.documentElement.classList.toggle("dark",e);var m=document.querySelector('meta[name="theme-color"]');if(m)m.content=e?"${COR_DA_BARRA.escuro}":"${COR_DA_BARRA.claro}"}catch(_){}})()`;
