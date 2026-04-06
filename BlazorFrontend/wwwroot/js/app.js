window.localStorageInterop = {
    setItem: function (key, value) {
        try {
            localStorage.setItem(key, value);
            return true;
        } catch (e) {
            console.error('Error saving to localStorage:', e);
            return false;
        }
    },
    getItem: function (key) {
        try {
            return localStorage.getItem(key) || '';
        } catch (e) {
            console.error('Error reading from localStorage:', e);
            return '';
        }
    },
    removeItem: function (key) {
        try {
            localStorage.removeItem(key);
            return true;
        } catch (e) {
            console.error('Error removing from localStorage:', e);
            return false;
        }
    }
};

window.showFilePicker = function (accept) {
    return new Promise((resolve) => {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = accept;
        input.style.display = 'none';

        input.onchange = function (e) {
            const file = e.target.files[0];
            resolve(file);
        };

        document.body.appendChild(input);
        input.click();
        document.body.removeChild(input);
    });
};

window.createFileInput = function (accept) {
    return new Promise((resolve) => {
        const input = document.createElement('input');
        input.type = 'file';
        input.accept = accept;
        input.style.display = 'none';

        input.onchange = function (e) {
            const file = e.target.files[0];
            resolve(file);
        };

        document.body.appendChild(input);
        input.click();
        setTimeout(() => {
            document.body.removeChild(input);
        }, 1000);
    });
};

window.scrollToBottom = function (element) {
    if (element) {
        element.scrollTop = element.scrollHeight;
    }
};

window.smoothScrollToBottom = function (element) {
    if (element) {
        element.scrollTo({
            top: element.scrollHeight,
            behavior: 'smooth'
        });
    }
};

window.focusElement = function (element) {
    if (element) {
        element.focus();
    }
};

window.scrollToElement = function (element) {
    if (element) {
        element.scrollIntoView({ behavior: 'smooth' });
    }
};

window.openAvatarModal = function () {
    const modal = document.getElementById('avatarModal');
    if (modal) {
        modal.style.display = 'flex';
        document.body.style.overflow = 'hidden';

        setTimeout(() => {
            modal.addEventListener('click', window.handleModalBackdropClick);
        }, 0);
    }
};

window.closeAvatarModal = function () {
    const modal = document.getElementById('avatarModal');
    if (modal) {
        modal.style.display = 'none';
        document.body.style.overflow = 'auto';

        modal.removeEventListener('click', window.handleModalBackdropClick);
    }
};

window.handleModalBackdropClick = function (e) {
    if (e.target.id === 'avatarModal') {
        window.closeAvatarModal();

        const dotNetHelper = window.avatarModalDotNetHelper;
        if (dotNetHelper) {
            dotNetHelper.invokeMethodAsync('ResetModalState');
        }
    }
};

window.openFilePicker = function () {
    const input = document.createElement('input');
    input.type = 'file';
    input.accept = '.jpg,.jpeg,.png,.gif,.webp';
    input.style.display = 'none';

    input.onchange = function (e) {
        const file = e.target.files[0];
        if (file) {
            const inputFile = document.querySelector('#avatarModal input[type="file"]');
            if (inputFile) {
                const dataTransfer = new DataTransfer();
                dataTransfer.items.add(file);
                inputFile.files = dataTransfer.files;

                const event = new Event('change', { bubbles: true });
                inputFile.dispatchEvent(event);

                console.log('File selected and event dispatched:', file.name);
            } else {
                console.error('Input file not found in modal');
            }
        }
    };

    document.body.appendChild(input);
    input.click();
    document.body.removeChild(input);
};

window.clickElement = function (element) {
    if (element) element.click();
};

document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
        window.closeAvatarModal();

        const dotNetHelper = window.avatarModalDotNetHelper;
        if (dotNetHelper) {
            dotNetHelper.invokeMethodAsync('ResetModalState');
        }
    }
});

window.setAvatarModalDotNetHelper = function (dotNetHelper) {
    window.avatarModalDotNetHelper = dotNetHelper;
};

window.isJsReady = true;
function initializeErrorHandling() {
    const errorUi = document.getElementById('blazor-error-ui');
    if (errorUi) {
        const reloadButton = errorUi.querySelector('.reload');
        const dismissButton = errorUi.querySelector('.dismiss');

        if (reloadButton) {
            reloadButton.addEventListener('click', function (e) {
                e.preventDefault();
                location.reload();
            });
        }

        if (dismissButton) {
            dismissButton.addEventListener('click', function () {
                errorUi.style.display = 'none';
            });
        }
    }
}

window.fileToBase64 = function (file) {
    return new Promise((resolve, reject) => {
        const reader = new FileReader();
        reader.readAsDataURL(file);
        reader.onload = () => resolve(reader.result);
        reader.onerror = error => reject(error);
    });
};

document.addEventListener('DOMContentLoaded', function () {
    initializeErrorHandling();
    console.log('Blazor app initialized successfully');
});

window.triggerFileInputClick = (elementId) => {
    document.getElementById(elementId).click();
};