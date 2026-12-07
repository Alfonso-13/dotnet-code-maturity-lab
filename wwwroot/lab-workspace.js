window.labWorkspace = {
    scrollLog: element => {
        if (element) element.scrollTop = element.scrollHeight;
    },
    copy: text => navigator.clipboard.writeText(text)
};
